namespace EKeyManager.Backend.Datenbank;

public sealed class Student
{
    public required int Matrikelnummer { get; init; }

    public required string Vorname { get; set; }

    public required string Nachname { get; set; }

    public required string Email { get; set; }
}
