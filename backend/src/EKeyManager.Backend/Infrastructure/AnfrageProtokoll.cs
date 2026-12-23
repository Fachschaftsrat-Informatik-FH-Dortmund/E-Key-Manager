using System.Diagnostics;

namespace EKeyManager.Backend.Infrastructure;

/// <summary>
/// Eine Protokollzeile je Anfrage, ohne Personendaten: Statt der aufgerufenen Adresse
/// steht dort die Routenvorlage, denn Pfad und Query können Matrikelnummern enthalten.
/// IP-Adresse, Header und Inhalte werden nicht protokolliert.
/// </summary>
public sealed class AnfrageProtokoll(RequestDelegate next, ILogger<AnfrageProtokoll> logger)
{
    public async Task InvokeAsync(HttpContext http)
    {
        var start = Stopwatch.GetTimestamp();
        // Vorab merken: Der Fehler-Handler setzt den Endpunkt zurück.
        var route = (http.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "(keine Route)";
        try
        {
            await next(http);
        }
        finally
        {
            logger.LogInformation(
                "{Methode} {Route} -> {Status} in {DauerMs} ms",
                Methode(http.Request.Method), route, http.Response.StatusCode,
                (long)Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        }
    }

    // Die Methode ist frei wählbarer Text des Aufrufers, deshalb nur bekannte Werte übernehmen.
    private static string Methode(string methode) =>
        HttpMethods.IsGet(methode) || HttpMethods.IsHead(methode) || HttpMethods.IsPost(methode)
        || HttpMethods.IsPut(methode) || HttpMethods.IsPatch(methode) || HttpMethods.IsDelete(methode)
        || HttpMethods.IsOptions(methode)
            ? methode
            : "(andere)";
}
