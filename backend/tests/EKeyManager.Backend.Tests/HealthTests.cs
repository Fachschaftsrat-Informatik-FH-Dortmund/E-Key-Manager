using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;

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
    public async Task Ohne_konfigurierte_Datenbank_meldet_nur_deren_Pruefung_503()
    {
        // Ausdrücklich leer, damit lokale User Secrets den Test nicht beeinflussen.
        await using var ohneDatenbank = factory.WithWebHostBuilder(host => host.UseSetting("ConnectionStrings:Ekey", ""));
        var client = ohneDatenbank.CreateClient();

        var datenbank = await client.GetAsync("/health/datenbank", TestContext.Current.CancellationToken);
        var health = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        await Problem.Pruefen(datenbank, HttpStatusCode.ServiceUnavailable, "datenbank_nicht_konfiguriert");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }

    [Fact]
    public async Task Unbekannter_Pfad_liefert_404_als_Problem_Details()
    {
        var antwort = await Angemeldet().GetAsync("/gibt-es-nicht", TestContext.Current.CancellationToken);

        await Problem.Pruefen(antwort, HttpStatusCode.NotFound, "not_found");
    }

    [Fact]
    public async Task Falsche_Methode_liefert_405_als_Problem_Details()
    {
        var antwort = await Angemeldet().PostAsync("/health", null, TestContext.Current.CancellationToken);

        await Problem.Pruefen(antwort, HttpStatusCode.MethodNotAllowed, "method_not_allowed");
    }

    // Ohne Anmeldung verrät der Dienst nicht einmal, welche Pfade es gibt.
    private HttpClient Angemeldet() => factory
        .WithWebHostBuilder(host => host.ConfigureTestServices(Testanmeldung.Einrichten))
        .CreateClient().Als(Testanmeldung.Ausgabe);
}
