namespace EKeyManager.Backend.Datenbank;

/// <summary>Schreibweisen aus <c>db.sql</c>. Trigger und Funktionen vergleichen genau diese Texte.</summary>
internal static class Datenbankwerte
{
    public static string Text(Besitzer wert) => wert switch
    {
        Datenbank.Besitzer.Fsr => "FSR",
        Datenbank.Besitzer.Student => "Student",
        Datenbank.Besitzer.Verloren => "verloren",
        _ => throw new ArgumentOutOfRangeException(nameof(wert)),
    };

    public static string Text(Zustand wert) => wert switch
    {
        Datenbank.Zustand.Funktioniert => "funktioniert",
        Datenbank.Zustand.Defekt => "defekt",
        Datenbank.Zustand.Gesperrt => "gesperrt",
        _ => throw new ArgumentOutOfRangeException(nameof(wert)),
    };

    public static string Text(Berechtigung wert) => wert switch
    {
        Datenbank.Berechtigung.Stud => "STUD",
        Datenbank.Berechtigung.Fsrf => "FSRF",
        Datenbank.Berechtigung.Fsr => "FSR",
        _ => throw new ArgumentOutOfRangeException(nameof(wert)),
    };

    public static Besitzer Besitzer(string text) => Enum.GetValues<Besitzer>().Single(wert => Text(wert) == text);

    public static Zustand Zustand(string text) => Enum.GetValues<Zustand>().Single(wert => Text(wert) == text);

    public static Berechtigung Berechtigung(string text) =>
        Enum.GetValues<Berechtigung>().Single(wert => Text(wert) == text);
}
