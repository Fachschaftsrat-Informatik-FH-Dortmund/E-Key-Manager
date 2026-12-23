using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EKeyManager.Backend.Tests;

internal static class Problem
{
    /// <summary>Prüft das gemeinsame Fehlerformat und gibt den Inhalt für weitere Prüfungen zurück.</summary>
    public static async Task<JsonElement> Pruefen(HttpResponseMessage antwort, HttpStatusCode status, string code)
    {
        Assert.Equal(status, antwort.StatusCode);
        Assert.Equal("application/problem+json", antwort.Content.Headers.ContentType?.MediaType);
        var inhalt = await antwort.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal((int)status, inhalt.GetProperty("status").GetInt32());
        Assert.Equal(code, inhalt.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(inhalt.GetProperty("title").GetString()));
        Assert.False(string.IsNullOrWhiteSpace(inhalt.GetProperty("traceId").GetString()));
        return inhalt;
    }
}
