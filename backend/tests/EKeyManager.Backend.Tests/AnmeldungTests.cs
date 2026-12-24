using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EKeyManager.Backend.Anmeldung;
using EKeyManager.Backend.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Options;

namespace EKeyManager.Backend.Tests;

public class AnmeldungTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Pfad = "/api/ich";

    private static CancellationToken Abbruch => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(Testanmeldung.Ausgabe, false)]
    [InlineData(Testanmeldung.Admin, true)]
    public async Task Mitglied_einer_Gruppe_kommt_hinein(string gruppe, bool admin)
    {
        var antwort = await Client().Als("andere-gruppe", gruppe).GetFromJsonAsync<JsonElement>(Pfad, Abbruch);

        Assert.Equal("Test Mitglied", antwort.GetProperty("name").GetString());
        Assert.Equal(admin, antwort.GetProperty("admin").GetBoolean());
    }

    [Theory]
    [InlineData]
    [InlineData("studierende")]
    [InlineData("EKEY-ADMIN")]
    [InlineData("ekey-admin,ekey-ausgabe")]
    public async Task Ohne_passende_Gruppe_kein_Zugriff(params string[] gruppen) =>
        await Problem.Pruefen(
            await Client().Als(gruppen).GetAsync(Pfad, Abbruch), HttpStatusCode.Forbidden, "forbidden");

    public static TheoryData<string, string?> UngueltigeToken => new()
    {
        { "kein Token", null },
        { "kein JWT", "unsinn" },
        { "abgelaufen", Testanmeldung.Token([Testanmeldung.Admin], gueltigeMinuten: -1) },
        { "fremde Anwendung", Testanmeldung.Token([Testanmeldung.Admin], audience: "fb4-app") },
        { "fremder Issuer", Testanmeldung.Token([Testanmeldung.Admin], issuer: "https://auth.fsrfb4.de/application/o/fb4-app/") },
        { "fremder Schlüssel", Testanmeldung.Token([Testanmeldung.Admin], schluessel: Testanmeldung.NeuerSchluessel()) },
        { "ohne Signatur", Testanmeldung.Token([Testanmeldung.Admin])[..^20] },
    };

    [Theory]
    [MemberData(nameof(UngueltigeToken))]
    public async Task Ungueltiges_Token_wird_abgelehnt(string fall, string? token)
    {
        _ = fall;
        var client = Client();
        if (token is not null)
        {
            client.MitToken(token);
        }

        await Problem.Pruefen(await client.GetAsync(Pfad, Abbruch), HttpStatusCode.Unauthorized, "unauthenticated");
    }

    [Theory]
    [InlineData("Authentik:Issuer")]
    [InlineData("Authentik:Audience")]
    public async Task Ohne_vollstaendige_Konfiguration_startet_der_Dienst_nicht(string schluessel)
    {
        // Ohne WebApplicationFactory, die bei einem gescheiterten Start mal diesen, mal einen eigenen Fehler meldet.
        await using var app = App(schluessel);

        var fehler = await Assert.ThrowsAsync<OptionsValidationException>(() => app.StartAsync(Abbruch));

        Assert.Contains("Authentik__Issuer", fehler.Message);
    }

    [Fact]
    public async Task Vergessener_Rechte_Eintrag_sperrt_und_Adminrecht_haelt_Ausgabe_fern()
    {
        await using var app = App();
        app.UseGrundgeruest();
        app.UseAnmeldung();
        app.MapGet("/vergessen", () => "ok");
        app.MapGet("/nur-admin", () => "ok").RequireAuthorization(Rollen.NurAdmin);
        await app.StartAsync(Abbruch);

        async Task<HttpStatusCode> Status(string pfad, params string[] gruppen) =>
            (await app.GetTestClient().Als(gruppen).GetAsync(pfad, Abbruch)).StatusCode;

        Assert.Equal(HttpStatusCode.Unauthorized, (await app.GetTestClient().GetAsync("/vergessen", Abbruch)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, await Status("/vergessen"));
        Assert.Equal(HttpStatusCode.OK, await Status("/vergessen", Testanmeldung.Ausgabe));
        Assert.Equal(HttpStatusCode.Forbidden, await Status("/nur-admin", Testanmeldung.Ausgabe));
        Assert.Equal(HttpStatusCode.OK, await Status("/nur-admin", Testanmeldung.Admin));
    }

    /// <summary>Nur Grundgerüst und Anmeldung, auf Wunsch ohne einen der Pflichtwerte.</summary>
    private static WebApplication App(string? fehlend = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration["Authentik:Issuer"] = Testanmeldung.Issuer;
        builder.Configuration["Authentik:Audience"] = Testanmeldung.Audience;
        if (fehlend is not null)
        {
            builder.Configuration[fehlend] = "";
        }

        builder.AddGrundgeruest();
        builder.AddAnmeldung();
        Testanmeldung.Einrichten(builder.Services);
        return builder.Build();
    }

    private HttpClient Client() => factory
        .WithWebHostBuilder(host => host.ConfigureTestServices(Testanmeldung.Einrichten)).CreateClient();
}
