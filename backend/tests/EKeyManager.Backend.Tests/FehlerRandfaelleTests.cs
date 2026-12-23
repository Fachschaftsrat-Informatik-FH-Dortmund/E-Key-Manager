using System.Net;
using System.Text;
using EKeyManager.Backend.Infrastructure;

namespace EKeyManager.Backend.Tests;

public class FehlerRandfaelleTests
{
    private static CancellationToken Abbruch => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{")]
    [InlineData("[]")]
    [InlineData("""{"zahl":null}""")]
    [InlineData("""{"zahl":1.5}""")]
    [InlineData("""{"zahl":2147483648}""")]
    public async Task Unbrauchbares_JSON_liefert_400(string json)
    {
        await using var anwendung = await TestAnwendung.Starten();

        var antwort = await anwendung.Client.PostAsync(
            "/json", new StringContent(json, Encoding.UTF8, "application/json"), Abbruch);

        await Problem.Pruefen(antwort, HttpStatusCode.BadRequest, "bad_request");
    }

    [Theory]
    [InlineData("/zahl")]
    [InlineData("/zahl?wert=")]
    [InlineData("/zahl?wert=2147483648")]
    [InlineData("/zahl?wert=-2147483649")]
    public async Task Fehlende_oder_zu_grosse_Zahl_liefert_400(string adresse)
    {
        await using var anwendung = await TestAnwendung.Starten();

        var antwort = await anwendung.Client.GetAsync(adresse, Abbruch);

        await Problem.Pruefen(antwort, HttpStatusCode.BadRequest, "bad_request");
    }

    [Theory]
    [InlineData("/zahl?wert=2147483647")]
    [InlineData("/zahl?wert=-2147483648")]
    public async Task Groesste_und_kleinste_Zahl_sind_gueltig(string adresse)
    {
        await using var anwendung = await TestAnwendung.Starten();

        var antwort = await anwendung.Client.GetAsync(adresse, Abbruch);

        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
    }

    [Fact]
    public async Task Falscher_Inhaltstyp_liefert_415()
    {
        await using var anwendung = await TestAnwendung.Starten();

        var antwort = await anwendung.Client.PostAsync(
            "/json", new StringContent("zahl=1", Encoding.UTF8, "text/plain"), Abbruch);

        await Problem.Pruefen(antwort, HttpStatusCode.UnsupportedMediaType, "unsupported_media_type");
    }

    [Fact]
    public async Task Zu_grosse_Anfrage_liefert_413_ohne_Ausnahmetext()
    {
        await using var anwendung = await TestAnwendung.Starten();

        var antwort = await anwendung.Client.GetAsync("/zu-gross", Abbruch);

        var problem = await Problem.Pruefen(antwort, HttpStatusCode.RequestEntityTooLarge, "payload_too_large");
        Assert.DoesNotContain(TestAnwendung.Geheim, problem.GetRawText());
        Assert.DoesNotContain(TestAnwendung.Geheim, anwendung.Protokoll);
    }

    // Der Vertragsdruck wird PDF anfordern. Auch dann müssen Fehler als JSON ankommen.
    [Theory]
    [InlineData("/fachfehler", HttpStatusCode.Conflict, "ekey_verliehen")]
    [InlineData("/absturz/x", HttpStatusCode.InternalServerError, "internal_error")]
    [InlineData("/gibt-es-nicht", HttpStatusCode.NotFound, "not_found")]
    public async Task Fehlerformat_gilt_auch_wenn_der_Aufrufer_kein_JSON_anfordert(
        string adresse, HttpStatusCode status, string code)
    {
        await using var anwendung = await TestAnwendung.Starten();
        anwendung.Client.DefaultRequestHeaders.Accept.ParseAdd("application/pdf");

        var antwort = await anwendung.Client.GetAsync(adresse, Abbruch);

        await Problem.Pruefen(antwort, status, code);
    }

    [Fact]
    public async Task Absturz_mitten_in_der_Antwort_bricht_ab_und_verraet_nichts_im_Protokoll()
    {
        await using var anwendung = await TestAnwendung.Starten();

        // Nie als vollständige Antwort ausgeben, sonst hält der Aufrufer sie für gültig.
        await Assert.ThrowsAnyAsync<Exception>(() => anwendung.Client.GetStringAsync("/mitten-in-der-antwort", Abbruch));

        Assert.Contains("System.InvalidOperationException", anwendung.Protokoll);
        Assert.DoesNotContain(TestAnwendung.Geheim, anwendung.Protokoll);
    }

    [Fact]
    public async Task Abbruch_durch_den_Aufrufer_ist_kein_Serverfehler()
    {
        await using var anwendung = await TestAnwendung.Starten();
        using var aufrufer = new CancellationTokenSource();

        var anfrage = anwendung.Client.GetAsync("/langsam", aufrufer.Token);
        await anwendung.LangsamBegonnen.Task.WaitAsync(TimeSpan.FromSeconds(10), Abbruch);
        await aufrufer.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => anfrage);

        await anwendung.WartenAuf("GET /langsam -> 499");
        Assert.DoesNotContain("Error:", anwendung.Protokoll);
    }

    [Fact]
    public async Task Abbruch_im_Server_ohne_Zutun_des_Aufrufers_ist_ein_Serverfehler()
    {
        await using var anwendung = await TestAnwendung.Starten();

        var antwort = await anwendung.Client.GetAsync("/zeitlimit", Abbruch);

        await Problem.Pruefen(antwort, HttpStatusCode.InternalServerError, "internal_error");
        Assert.DoesNotContain(TestAnwendung.Geheim, anwendung.Protokoll);
    }

    [Fact]
    public async Task Erwartete_Fehler_erscheinen_nicht_als_Serverfehler_im_Protokoll()
    {
        await using var anwendung = await TestAnwendung.Starten();

        await anwendung.Client.GetAsync("/fachfehler", Abbruch);
        await anwendung.Client.GetAsync("/zahl?wert=x", Abbruch);

        Assert.DoesNotContain("Error:", anwendung.Protokoll);
    }

    [Fact]
    public async Task Erfundene_Methode_steht_nicht_im_Protokoll()
    {
        await using var anwendung = await TestAnwendung.Starten();

        await anwendung.Client.SendAsync(new HttpRequestMessage(new HttpMethod("GEHEIM"), "/fachfehler"), Abbruch);

        Assert.Contains("(andere)", anwendung.Protokoll);
        Assert.DoesNotContain("GEHEIM", anwendung.Protokoll);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(499)]
    public void Fachlicher_Fehler_erlaubt_4xx(int status) =>
        Assert.Equal(status, new ApiException(status, "code", "Titel").Status);

    // Mit 200 sähe ein Fehler wie ein Erfolg aus, mit 5xx bliebe er unprotokolliert.
    [Theory]
    [InlineData(200)]
    [InlineData(399)]
    [InlineData(500)]
    public void Fachlicher_Fehler_lehnt_andere_Status_ab(int status) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new ApiException(status, "code", "Titel"));
}
