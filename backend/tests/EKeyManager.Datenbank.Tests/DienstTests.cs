using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EKeyManager.Datenbank.Tests;

/// <summary>Der gestartete Dienst und der Befehl <c>migrieren</c>.</summary>
public class DienstTests(PostgresServer server)
{
    private static CancellationToken Abbruch => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Start_und_Health_migrieren_nicht()
    {
        var db = await server.NeueDatenbank();
        await using var dienst = Dienst(db.Verbindungszeichenfolge);

        var antwort = await dienst.CreateClient().GetAsync("/health/datenbank", Abbruch);

        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        Assert.Empty(await db.Zeilen("SELECT 1 FROM pg_tables WHERE tablename = '__EkeyMigrationsHistory'"));
    }

    [Fact]
    public async Task Ausgefallene_Datenbank_meldet_503_ohne_Zugangsdaten_und_Health_bleibt_ok()
    {
        await using var dienst = Dienst("Host=127.0.0.1;Port=1;Username=test;Password=erfunden;Database=x");
        var client = dienst.CreateClient();

        var datenbank = await client.GetAsync("/health/datenbank", Abbruch);
        var health = await client.GetAsync("/health", Abbruch);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, datenbank.StatusCode);
        var inhalt = await datenbank.Content.ReadAsStringAsync(Abbruch);
        Assert.Contains("datenbank_nicht_erreichbar", inhalt);
        Assert.DoesNotContain("127.0.0.1", inhalt);
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }

    [Fact]
    public async Task Befehl_migriert_und_beendet_sich()
    {
        var db = await server.NeueDatenbank();

        var (code, ausgabe) = await Befehl(db.Verbindungszeichenfolge);

        Assert.True(code == 0, ausgabe);
        Assert.Contains("EineOffeneAusleiheJeEkey", ausgabe);
        Assert.DoesNotContain("fail:", ausgabe);
        Assert.Contains(Schema.Index, await Schema.Vollstaendig(db));
    }

    [Fact]
    public async Task Befehl_nennt_Dubletten_und_endet_mit_Fehlercode()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();
        await db.Ausleihen(TestDatenbank.AndererStudent);

        var (code, ausgabe) = await Befehl(db.Verbindungszeichenfolge);

        Assert.Equal(1, code);
        Assert.Contains("Migration abgebrochen: Diese E-Keys haben mehrere offene Ausleihen: TESTKEY1.", ausgabe);
    }

    [Theory]
    [InlineData("", "ConnectionStrings__Ekey ist nicht gesetzt.")]
    [InlineData("Host=127.0.0.1;Port=1;Username=test;Password=erfunden;Database=x", "Keine Verbindung zur Datenbank")]
    public async Task Befehl_ohne_Datenbank_endet_mit_Fehlercode(string verbindung, string meldung)
    {
        var (code, ausgabe) = await Befehl(verbindung);

        Assert.Equal(1, code);
        Assert.Contains(meldung, ausgabe);
        Assert.DoesNotContain("erfunden", ausgabe);
    }

    private static WebApplicationFactory<Program> Dienst(string verbindung) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(
            host => host.UseSetting("ConnectionStrings:Ekey", verbindung));

    private static async Task<(int Code, string Ausgabe)> Befehl(string verbindung)
    {
        var start = new ProcessStartInfo("dotnet",
            [Path.Combine(AppContext.BaseDirectory, "EKeyManager.Backend.dll"), "migrieren"])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardErrorEncoding = System.Text.Encoding.UTF8,
            WorkingDirectory = AppContext.BaseDirectory,
            Environment = { ["ConnectionStrings__Ekey"] = verbindung, ["DOTNET_ENVIRONMENT"] = "Production" },
        };
        using var prozess = Process.Start(start)!;
        var ausgabe = prozess.StandardOutput.ReadToEndAsync(Abbruch);
        var fehler = prozess.StandardError.ReadToEndAsync(Abbruch);
        await prozess.WaitForExitAsync(Abbruch).WaitAsync(TimeSpan.FromSeconds(30), Abbruch);
        return (prozess.ExitCode, await ausgabe + await fehler);
    }
}
