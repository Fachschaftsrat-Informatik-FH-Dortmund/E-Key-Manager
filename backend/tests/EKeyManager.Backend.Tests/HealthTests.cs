using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EKeyManager.Backend.Tests;

/// <summary>Prüft die echte Anwendung aus Program.cs.</summary>
public class HealthTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Health_nennt_Status_und_Version()
    {
        var antwort = await factory.CreateClient().GetAsync("/health", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var inhalt = await antwort.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal("ok", inhalt.GetProperty("status").GetString());
        Assert.False(string.IsNullOrWhiteSpace(inhalt.GetProperty("version").GetString()));
    }

    [Fact]
    public async Task Unbekannter_Pfad_liefert_404_als_Problem_Details()
    {
        var antwort = await factory.CreateClient().GetAsync("/gibt-es-nicht", TestContext.Current.CancellationToken);

        await Problem.Pruefen(antwort, HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task Falsche_Methode_liefert_405_als_Problem_Details()
    {
        var antwort = await factory.CreateClient().PostAsync("/health", null, TestContext.Current.CancellationToken);

        await Problem.Pruefen(antwort, HttpStatusCode.MethodNotAllowed, "method_not_allowed");
    }
}
