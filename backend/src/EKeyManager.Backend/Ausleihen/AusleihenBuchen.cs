using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using EKeyManager.Backend.Datenbank;
using EKeyManager.Backend.Infrastructure;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace EKeyManager.Backend.Ausleihen;

/// <summary>
/// Ausleihe und Rückgabe. Das Pfand buchen Trigger und Funktionen der Datenbank. Sie prüfen
/// kaum etwas, deshalb prüft der Dienst vorher und hält den E-Key dabei fest.
/// </summary>
public static class AusleihenBuchen
{
    public static void MapAusleihenBuchen(this IEndpointRouteBuilder api)
    {
        api.MapPost("/ausleihen", Ausleihen)
            .WithSummary("E-Key ausleihen und 25 € Pfand buchen. Legt den Studenten bei Bedarf an.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        api.MapPost("/ausleihen/{ausleihNr:int}/rueckgabe", Zurueckgeben)
            .WithSummary("E-Key zurücknehmen und das Pfand als ausgezahlt buchen.")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<Created<AusleiheAntwort>> Ausleihen(
        NeueAusleihe auftrag, ClaimsPrincipal benutzer, EkeyDbContext db)
    {
        await using var transaktion = await db.Database.BeginTransactionAsync();
        var ekey = await db.EkeyFesthalten(auftrag.EkeyId);
        if (ekey.Besitzer != Besitzer.Fsr)
        {
            throw new ApiException(409, "ekey_nicht_beim_fsr", "Der E-Key ist nicht beim Fachschaftsrat.");
        }

        if (ekey.Zustand != Zustand.Funktioniert)
        {
            throw new ApiException(409, "ekey_nicht_nutzbar", "Der E-Key ist defekt oder gesperrt.");
        }

        var geaendert = await StudentUebernehmen(auftrag, db);
        var ausleihe = new Ausleihe
        {
            Matrikelnummer = auftrag.Student.Matrikelnummer,
            EkeyId = ekey.EkeyId,
            // Uhr der Datenbank, weil sie auch das Ende setzt.
            Beginn = await db.Database.SqlQuery<DateTimeOffset>($"SELECT now() AS \"Value\"").SingleAsync(),
            Notiz = auftrag.Notiz,
            HatStudienbescheinigung = auftrag.HatStudienbescheinigung,
        };
        db.Ausleihen.Add(ausleihe);
        await db.SaveChangesAsync();

        if (geaendert)
        {
            db.Vorgaenge.Add(new Vorgang(benutzer, VorgangArt.StudentGeaendert, ekey.EkeyId, ausleihe.AusleihNr));
        }

        db.Vorgaenge.Add(new Vorgang(benutzer, VorgangArt.Ausleihe, ekey.EkeyId, ausleihe.AusleihNr));
        await db.SaveChangesAsync();
        await transaktion.CommitAsync();
        return TypedResults.Created((string?)null, await Antwort(db, ausleihe.AusleihNr));
    }

    /// <returns>Ob vorhandene Stammdaten ersetzt wurden.</returns>
    private static async Task<bool> StudentUebernehmen(NeueAusleihe auftrag, EkeyDbContext db)
    {
        var (nummer, vorname, nachname, email) = auftrag.Student.Bereinigt();
        // Festhalten, damit niemand gleichzeitig zwei E-Keys bekommt.
        var student = (await db.Studierende
            .FromSql($"SELECT * FROM student WHERE matrnr = {nummer} FOR UPDATE").ToListAsync()).SingleOrDefault();
        if (student is null)
        {
            db.Studierende.Add(new Student
            {
                Matrikelnummer = nummer,
                Vorname = vorname,
                Nachname = nachname,
                Email = email,
            });
            return false;
        }

        if (await db.Ausleihen.AnyAsync(a => a.Matrikelnummer == nummer && a.Ende == null))
        {
            throw new ApiException(409, "student_hat_ausleihe", "Zu dieser Matrikelnummer gibt es bereits eine offene Ausleihe.");
        }

        if (student.Vorname == vorname && student.Nachname == nachname
            && string.Equals(student.Email, email, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        // Nie stillschweigend: Ein Tippfehler in der Nummer überschriebe sonst fremde Daten.
        if (!auftrag.StammdatenErsetzen)
        {
            throw new ApiException(409, "student_weicht_ab", "Zu dieser Matrikelnummer sind andere Daten gespeichert.");
        }

        student.Vorname = vorname;
        student.Nachname = nachname;
        student.Email = email;
        return true;
    }

    private static async Task<AusleiheAntwort> Zurueckgeben(int ausleihNr, ClaimsPrincipal benutzer, EkeyDbContext db)
    {
        await using var transaktion = await db.Database.BeginTransactionAsync();
        var ekeyId = (await Antwort(db, ausleihNr)).EkeyId ?? throw Widerspruch();
        var ekey = await db.EkeyFesthalten(ekeyId);
        // Erst jetzt prüfen: Bis hierher kann jemand anderes die Ausleihe beendet haben.
        if ((await Antwort(db, ausleihNr)).Ende is not null)
        {
            throw new ApiException(409, "ausleihe_beendet", "Diese Ausleihe ist bereits beendet.");
        }

        if (ekey.Besitzer != Besitzer.Student || ekey.Zustand == Zustand.Gesperrt)
        {
            // Die Funktion beendete die Ausleihe trotzdem, aber ohne Auszahlung.
            throw Widerspruch();
        }

        await db.Database.ExecuteSqlAsync($"SELECT keyzurueckgeben({ekeyId})");
        db.Vorgaenge.Add(new Vorgang(benutzer, VorgangArt.Rueckgabe, ekeyId, ausleihNr));
        await db.SaveChangesAsync();
        await transaktion.CommitAsync();
        return await Antwort(db, ausleihNr);
    }

    private static async Task<AusleiheAntwort> Antwort(EkeyDbContext db, int ausleihNr) =>
        await db.Ausleihen.Where(a => a.AusleihNr == ausleihNr).Select(AusleiheAntwort.Aus).SingleOrDefaultAsync()
        ?? throw new ApiException(404, "ausleihe_unbekannt", "Diese Ausleihe gibt es nicht.");

    internal static ApiException Widerspruch() => new(
        409, "bestand_widerspruechlich", "Ausleihe und E-Key passen nicht zusammen. Bitte die Konsistenzprüfung ausführen lassen.");

    public sealed record NeueAusleihe(
        string EkeyId,
        StudentEingabe Student,
        bool HatStudienbescheinigung,
        string? Notiz = null,
        [property: Description("Nötig, wenn zur Matrikelnummer andere Daten gespeichert sind (student_weicht_ab).")]
        bool StammdatenErsetzen = false);
}

public sealed record StudentEingabe(
    [Range(1_000_000, 9_999_999, ErrorMessage = "Die Matrikelnummer hat sieben Ziffern.")] int Matrikelnummer,
    [Required(ErrorMessage = "Der Vorname fehlt.")] string Vorname,
    [Required(ErrorMessage = "Der Nachname fehlt.")] string Nachname,
    [RegularExpression(@"\s*[^@\s]+@stud\.fh-dortmund\.de\s*", ErrorMessage = "Nur Adressen mit @stud.fh-dortmund.de.")]
    string Email)
{
    public StudentEingabe Bereinigt() => new(Matrikelnummer, Vorname.Trim(), Nachname.Trim(), Email.Trim());
}
