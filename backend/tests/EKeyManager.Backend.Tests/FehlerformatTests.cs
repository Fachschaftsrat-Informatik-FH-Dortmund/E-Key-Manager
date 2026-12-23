using System.Net;
using System.Text;

namespace EKeyManager.Backend.Tests;

public class FehlerformatTests
{
    [Fact]
    public async Task Fachlicher_Fehler_behaelt_Status_Code_und_Meldung()
    {
        await using var anwendung = await TestAnwendung.Starten();

        var antwort = await anwendung.Client.GetAsync("/fachfehler", TestContext.Current.CancellationToken);

        var problem = await Problem.Pruefen(antwort, HttpStatusCode.Conflict, "ekey_verliehen");
        Assert.Equal("Der E-Key ist verliehen.", problem.GetProperty("title").GetString());
    }

    // Development eigens prüfen: Dort verhält sich ASP.NET Core bei Fehlern anders.
    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task Unerwarteter_Fehler_verraet_keine_Einzelheiten(string umgebung)
    {
        await using var anwendung = await TestAnwendung.Starten(umgebung);

        var antwort = await anwendung.Client.GetAsync(
            $"/absturz/{TestAnwendung.Geheim}", TestContext.Current.CancellationToken);

        var problem = await Problem.Pruefen(antwort, HttpStatusCode.InternalServerError, "internal_error");
        Assert.DoesNotContain(TestAnwendung.Geheim, problem.GetRawText());
        Assert.DoesNotContain("InvalidOperationException", problem.GetRawText());
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task Ungueltige_Eingaben_liefern_400_ohne_den_Wert_zu_wiederholen(string umgebung)
    {
        await using var anwendung = await TestAnwendung.Starten(umgebung);

        var query = await anwendung.Client.GetAsync(
            $"/zahl?wert={TestAnwendung.Geheim}", TestContext.Current.CancellationToken);
        var json = await anwendung.Client.PostAsync(
            "/json",
            new StringContent($$"""{"zahl":"{{TestAnwendung.Geheim}}"}""", Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);

        foreach (var antwort in new[] { query, json })
        {
            var problem = await Problem.Pruefen(antwort, HttpStatusCode.BadRequest, "bad_request");
            Assert.DoesNotContain(TestAnwendung.Geheim, problem.GetRawText());
        }

        Assert.DoesNotContain(TestAnwendung.Geheim, anwendung.Protokoll);
    }
}
