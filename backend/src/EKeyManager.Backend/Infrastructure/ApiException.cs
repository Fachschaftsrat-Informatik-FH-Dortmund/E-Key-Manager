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
    // Mit 2xx sähe der Fehler wie ein Erfolg aus, mit 5xx bliebe er unprotokolliert.
    public int Status { get; } = status is >= 400 and <= 499
        ? status
        : throw new ArgumentOutOfRangeException(nameof(status), status, "Fachliche Fehler haben den Status 4xx.");

    public string Code { get; } = code;
}
