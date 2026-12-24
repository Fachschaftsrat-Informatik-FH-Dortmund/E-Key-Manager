using System.Linq.Expressions;
using EKeyManager.Backend.Datenbank;

namespace EKeyManager.Backend.Ausleihen;

/// <summary>E-Key, Pfand und Student können bei Altdaten fehlen.</summary>
public sealed record AusleiheAntwort(
    int AusleihNr,
    string? EkeyId,
    DateTimeOffset Beginn,
    DateTimeOffset? Ende,
    int? Pfand,
    string? Notiz,
    DateOnly? LetzteRueckmeldung,
    bool? HatStudienbescheinigung,
    StudentAntwort? Student)
{
    public static readonly Expression<Func<Ausleihe, AusleiheAntwort>> Aus = a => new AusleiheAntwort(
        a.AusleihNr, a.EkeyId, a.Beginn, a.Ende, a.Pfand, a.Notiz, a.LetzteRueckmeldung, a.HatStudienbescheinigung,
        a.Student == null
            ? null
            : new StudentAntwort(a.Student.Matrikelnummer, a.Student.Vorname, a.Student.Nachname, a.Student.Email));
}

public sealed record StudentAntwort(int Matrikelnummer, string Vorname, string Nachname, string Email);
