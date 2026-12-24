using System.ComponentModel;
using System.Security.Claims;
using EKeyManager.Backend.Anmeldung;
using EKeyManager.Backend.Ausleihen;
using EKeyManager.Backend.Datenbank;
using EKeyManager.Backend.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EKeyManager.Backend.Ekeys;

/// <summary>Sperren, entsperren und gesperrte E-Keys zurücknehmen, über die Funktionen der Datenbank.</summary>
public static class EkeysSperren
{
    public static void MapEkeysSperren(this IEndpointRouteBuilder api)
    {
        var ekey = api.MapGroup("/ekeys/{ekeyId}")
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        ekey.MapPost("/sperren", Sperren)
            .WithSummary("E-Key sperren. Eine offene Ausleihe endet, das Pfand wird einbehalten.");
        ekey.MapPost("/zuruecknehmen", Zuruecknehmen).RequireAuthorization(Rollen.NurAdmin)
            .WithSummary("Gesperrten E-Key wieder in den Bestand nehmen, er bleibt gesperrt. Nur Admins.");
        ekey.MapPost("/entsperren", Entsperren).RequireAuthorization(Rollen.NurAdmin)
            .WithSummary("Gesperrten E-Key im Bestand wieder freigeben. Nur Admins.");
    }

    private static async Task<Ekey> Sperren(string ekeyId, ClaimsPrincipal benutzer, EkeyDbContext db)
    {
        await using var transaktion = await db.Database.BeginTransactionAsync();
        var ekey = await db.EkeyFesthalten(ekeyId);
        if (ekey.Zustand == Zustand.Gesperrt)
        {
            throw new ApiException(409, "ekey_bereits_gesperrt", "Der E-Key ist bereits gesperrt.");
        }

        var ausleihNr = await db.Ausleihen.Where(a => a.EkeyId == ekeyId && a.Ende == null)
            .Select(a => (int?)a.AusleihNr).SingleOrDefaultAsync();
        if ((ekey.Besitzer == Besitzer.Fsr) != (ausleihNr is null))
        {
            throw AusleihenBuchen.Widerspruch();
        }

        await db.Database.ExecuteSqlAsync($"SELECT keysperren({ekeyId})");
        return await Abschliessen(db, ekey, new Vorgang(benutzer, VorgangArt.Sperrung, ekeyId, ausleihNr));
    }

    private static async Task<Ekey> Zuruecknehmen(string ekeyId, ClaimsPrincipal benutzer, EkeyDbContext db)
    {
        await using var transaktion = await db.Database.BeginTransactionAsync();
        var ekey = await GesperrterEkey(db, ekeyId);
        if (ekey.Besitzer == Besitzer.Fsr)
        {
            throw new ApiException(409, "ekey_bereits_beim_fsr", "Der E-Key ist bereits beim Fachschaftsrat.");
        }

        await db.Database.ExecuteSqlAsync($"SELECT keyzurueck({ekeyId})");
        return await Abschliessen(db, ekey, new Vorgang(benutzer, VorgangArt.GesperrtZurueckgenommen, ekeyId));
    }

    private static async Task<Ekey> Entsperren(
        string ekeyId, Entsperrung entsperrung, ClaimsPrincipal benutzer, EkeyDbContext db)
    {
        await using var transaktion = await db.Database.BeginTransactionAsync();
        var ekey = await GesperrterEkey(db, ekeyId);
        if (ekey.Besitzer != Besitzer.Fsr)
        {
            throw new ApiException(409, "ekey_nicht_beim_fsr", "Der E-Key ist nicht beim Fachschaftsrat.");
        }

        await db.Database.ExecuteSqlAsync($"SELECT keyentsperren({ekeyId}, {entsperrung.Notiz})");
        return await Abschliessen(db, ekey, new Vorgang(benutzer, VorgangArt.Entsperrung, ekeyId));
    }

    private static async Task<Ekey> GesperrterEkey(EkeyDbContext db, string ekeyId)
    {
        var ekey = await db.EkeyFesthalten(ekeyId);
        return ekey.Zustand == Zustand.Gesperrt
            ? ekey
            : throw new ApiException(409, "ekey_nicht_gesperrt", "Der E-Key ist nicht gesperrt.");
    }

    private static async Task<Ekey> Abschliessen(EkeyDbContext db, Ekey ekey, Vorgang vorgang)
    {
        db.Vorgaenge.Add(vorgang);
        await db.SaveChangesAsync();
        // Die Funktion hat den E-Key an EF vorbei geändert.
        await db.Entry(ekey).ReloadAsync();
        await db.Database.CommitTransactionAsync();
        return ekey;
    }

    public sealed record Entsperrung(
        [property: Description("Ersetzt die bisherige Notiz, ohne Angabe wird sie gelöscht.")] string? Notiz = null);
}
