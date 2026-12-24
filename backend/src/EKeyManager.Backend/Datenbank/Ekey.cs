using System.Text.Json.Serialization;

namespace EKeyManager.Backend.Datenbank;

public enum Besitzer
{
    [JsonStringEnumMemberName("FSR")]
    Fsr,
    Student,
    [JsonStringEnumMemberName("verloren")]
    Verloren,
}

public enum Zustand
{
    [JsonStringEnumMemberName("funktioniert")]
    Funktioniert,
    [JsonStringEnumMemberName("defekt")]
    Defekt,
    [JsonStringEnumMemberName("gesperrt")]
    Gesperrt,
}

public enum Berechtigung
{
    [JsonStringEnumMemberName("STUD")]
    Stud,
    [JsonStringEnumMemberName("FSRF")]
    Fsrf,
    [JsonStringEnumMemberName("FSR")]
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
