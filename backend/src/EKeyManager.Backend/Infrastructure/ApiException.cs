namespace EKeyManager.Backend.Infrastructure;

/// <summary>
/// Erwarteter fachlicher Fehler. <paramref name="titel"/> geht an die Oberfläche und
/// darf deshalb keine Personendaten enthalten.
/// </summary>
/// <param name="status">HTTP-Status, 4xx.</param>
/// <param name="code">Maschinenlesbarer Fehlercode in snake_case.</param>
/// <param name="titel">Meldung für Menschen.</param>
public sealed class ApiException(int status, string code, string titel) : Exception(titel)
{
    public int Status { get; } = status;

    public string Code { get; } = code;
}
