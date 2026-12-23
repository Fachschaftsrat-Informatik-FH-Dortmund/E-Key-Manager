namespace EKeyManager.Backend.Tests;

public class ProtokollTests
{
    [Fact]
    public async Task Anfrage_erscheint_mit_Routenvorlage_statt_mit_Pfad_und_Query()
    {
        await using var anwendung = await TestAnwendung.Starten();

        await anwendung.Client.GetAsync(
            $"/ok/{TestAnwendung.Geheim}?matrikelnr={TestAnwendung.Geheim}", TestContext.Current.CancellationToken);

        Assert.Contains("GET /ok/{wert} -> 200", anwendung.Protokoll);
        Assert.DoesNotContain(TestAnwendung.Geheim, anwendung.Protokoll);
    }

    [Fact]
    public async Task Unbekannter_Pfad_erscheint_nicht_im_Protokoll()
    {
        await using var anwendung = await TestAnwendung.Starten();

        await anwendung.Client.GetAsync($"/{TestAnwendung.Geheim}", TestContext.Current.CancellationToken);

        Assert.Contains("GET (keine Route) -> 404", anwendung.Protokoll);
        Assert.DoesNotContain(TestAnwendung.Geheim, anwendung.Protokoll);
    }

    [Fact]
    public async Task Unerwarteter_Fehler_ist_auffindbar_aber_ohne_Ausnahmetext()
    {
        await using var anwendung = await TestAnwendung.Starten();

        var antwort = await anwendung.Client.GetAsync(
            $"/absturz/{TestAnwendung.Geheim}", TestContext.Current.CancellationToken);

        var problem = await Problem.Pruefen(antwort, System.Net.HttpStatusCode.InternalServerError, "internal_error");
        Assert.Contains("System.InvalidOperationException <- System.FormatException", anwendung.Protokoll);
        Assert.Contains(problem.GetProperty("traceId").GetString()!, anwendung.Protokoll);
        Assert.Contains("GET /absturz/{wert} -> 500", anwendung.Protokoll);
        Assert.DoesNotContain(TestAnwendung.Geheim, anwendung.Protokoll);
    }
}
