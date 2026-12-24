namespace EKeyManager.Backend.Anmeldung;

/// <summary>Gruppen in Authentik. Eigene Benutzer oder Rollen führt der Dienst nicht.</summary>
public static class Rollen
{
    public const string Ausgabe = "ekey-ausgabe";

    public const string Admin = "ekey-admin";

    /// <summary>Richtlinie für <c>RequireAuthorization</c>. Ohne sie genügt eine der beiden Gruppen.</summary>
    public const string NurAdmin = "nur-admin";
}
