namespace EKeyManager.Backend.Datenbank;

/// <summary>
/// Beim Einfügen bucht ein Trigger das Pfand in der Kasse und setzt den Besitzer des E-Keys.
/// Beendet wird eine Ausleihe nur über <c>keyzurueckgeben</c> oder <c>keysperren</c>. Wer
/// <see cref="Ende"/> direkt setzt, umgeht die Auszahlung.
/// </summary>
public sealed class Ausleihe
{
    public int AusleihNr { get; private set; }

    // Die Spalten sind in der Datenbank optional, deshalb auch hier. Neue Ausleihen brauchen beide.
    public int? Matrikelnummer { get; init; }

    public string? EkeyId { get; init; }

    public required DateTimeOffset Beginn { get; init; }

    public DateTimeOffset? Ende { get; private set; }

    public string? Notiz { get; set; }

    public DateOnly? LetzteRueckmeldung { get; set; }

    public bool? HatStudienbescheinigung { get; set; }

    /// <summary>In Euro. Ohne Angabe gilt der Standardwert der Datenbank.</summary>
    public int? Pfand { get; init; }

    public Student? Student { get; init; }

    public Ekey? Ekey { get; init; }
}
