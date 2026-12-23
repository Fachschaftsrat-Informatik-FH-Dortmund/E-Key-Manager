namespace EKeyManager.Backend.Datenbank;

public enum Besitzer
{
    Fsr,
    Student,
    Verloren,
}

public enum Zustand
{
    Funktioniert,
    Defekt,
    Gesperrt,
}

public enum Berechtigung
{
    Stud,
    Fsrf,
    Fsr,
}

public sealed class Ekey
{
    public required string EkeyId { get; init; }

    public required Besitzer Besitzer { get; set; }

    public required Zustand Zustand { get; set; }

    public required Berechtigung Berechtigung { get; set; }

    public string? Notiz { get; set; }
}
