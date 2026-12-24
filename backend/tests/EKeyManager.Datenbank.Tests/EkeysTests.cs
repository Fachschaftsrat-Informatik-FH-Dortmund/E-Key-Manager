using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EKeyManager.Backend.Tests;

namespace EKeyManager.Datenbank.Tests;

/// <summary>E-Keys verwalten, sperren und entsperren über die API, mit der eingeschränkten Rolle des Dienstes.</summary>
public class EkeysTests(PostgresServer server)
{
    private const string Pfad = $"/api/ekeys/{TestDatenbank.Key}";

    private static CancellationToken Abbruch => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Anlegen_aendern_und_loeschen_steht_im_Protokoll()
    {
        var db = await server.Migriert.NeueDatenbank();
        await using var dienst = new Testdienst(db);

        var angelegt = await dienst.Admin.PostAsJsonAsync(
            "/api/ekeys", new { ekeyId = "24CHR0001", berechtigung = "STUD", besitzer = "Student" }, Abbruch);
        Assert.Equal(HttpStatusCode.Created, angelegt.StatusCode);
        Assert.Equal(["24CHR0001|FSR|funktioniert|STUD|NULL"], await db.Zeilen("SELECT * FROM ekey"));

        var geaendert = await dienst.Admin.PutAsJsonAsync(
            "/api/ekeys/24CHR0001", new { berechtigung = "FSRF", notiz = "Kratzer" }, Abbruch);
        Assert.Equal(HttpStatusCode.OK, geaendert.StatusCode);
        Assert.Equal(["24CHR0001|FSR|funktioniert|FSRF|Kratzer"], await db.Zeilen("SELECT * FROM ekey"));

        var geloescht = await dienst.Admin.DeleteAsync("/api/ekeys/24CHR0001", Abbruch);
        Assert.Equal(HttpStatusCode.NoContent, geloescht.StatusCode);
        Assert.Empty(await db.Zeilen("SELECT * FROM ekey"));
        Assert.Equal(["ekey_angelegt", "ekey_geaendert", "ekey_geloescht"], await Arten(db));
    }

    [Theory]
    [InlineData("""{"ekeyId":"KURZ","berechtigung":"STUD"}""")]
    [InlineData("""{"ekeyId":"24CHR 001","berechtigung":"STUD"}""")]
    [InlineData("""{"ekeyId":"24CHR0001,24CHR0002","berechtigung":"STUD"}""")]
    [InlineData("""{"ekeyId":"24CHR0001","berechtigung":"ALLE"}""")]
    [InlineData("""{"ekeyId":"24CHR0001","berechtigung":0}""")]
    [InlineData("""{"ekeyId":"24CHR0001"}""")]
    public async Task Ungueltiger_neuer_Key_wird_abgelehnt(string inhalt)
    {
        var db = await server.Migriert.NeueDatenbank();
        await using var dienst = new Testdienst(db);

        var antwort = await dienst.Admin.PostAsync("/api/ekeys", new StringContent(inhalt, null, "application/json"), Abbruch);

        await Problem.Pruefen(antwort, HttpStatusCode.BadRequest, "bad_request");
        Assert.Empty(await db.Zeilen("SELECT * FROM ekey"));
    }

    [Fact]
    public async Task Vorhandene_Nummer_laesst_sich_nicht_erneut_anlegen()
    {
        var db = await server.Migriert.NeueDatenbank();
        await db.Sql("INSERT INTO ekey VALUES ('24CHR0001', 'Student', 'gesperrt', 'FSR', 'alt')");
        await using var dienst = new Testdienst(db);

        var antwort = await dienst.Admin.PostAsJsonAsync(
            "/api/ekeys", new { ekeyId = "24CHR0001", berechtigung = "STUD" }, Abbruch);

        await Problem.Pruefen(antwort, HttpStatusCode.Conflict, "ekey_vorhanden");
        Assert.Equal(["24CHR0001|Student|gesperrt|FSR|alt"], await db.Zeilen("SELECT * FROM ekey"));
        Assert.Empty(await db.Vorgaenge());
    }

    [Fact]
    public async Task Key_mit_Ausleihen_laesst_sich_nicht_loeschen()
    {
        var db = await MitKey();
        await db.Ausleihen();
        await db.Zurueckgeben();
        await using var dienst = new Testdienst(db);

        await Problem.Pruefen(
            await dienst.Admin.DeleteAsync(Pfad, Abbruch), HttpStatusCode.Conflict, "ekey_hat_ausleihen");

        Assert.Equal("FSR|funktioniert", await db.KeyStand());
    }

    [Fact]
    public async Task Ausgabe_sperrt_einen_verliehenen_Key_und_das_Pfand_bleibt_beim_FSR()
    {
        var db = await MitKey();
        await db.Ausleihen();
        await using var dienst = new Testdienst(db);

        var antwort = await dienst.Senden($"{Pfad}/sperren");

        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        Assert.Equal("gesperrt",
            (await antwort.Content.ReadFromJsonAsync<JsonElement>(Abbruch)).GetProperty("zustand").GetString());
        Assert.Equal(["A-Ekey-1|15|0|1000001"], await db.Ausgaben());
        Assert.Equal("Student|gesperrt", await db.KeyStand());
        Assert.Equal(["sperrung|TESTKEY1|1|testkennung|Test Mitglied"], await db.Vorgaenge());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Sperren_eines_Keys_beim_FSR_bucht_nichts()
    {
        var db = await MitKey();
        await using var dienst = new Testdienst(db);

        Assert.Equal(HttpStatusCode.OK, (await dienst.Senden($"{Pfad}/sperren")).StatusCode);

        Assert.Empty(await db.Ausgaben());
        Assert.Equal("FSR|gesperrt", await db.KeyStand());
        Assert.Equal(["sperrung|TESTKEY1|NULL|testkennung|Test Mitglied"], await db.Vorgaenge());
    }

    [Fact]
    public async Task Gesperrter_Key_kommt_ueber_Zuruecknehmen_und_Entsperren_wieder_in_den_Umlauf()
    {
        var db = await MitKey();
        await db.Ausleihen();
        await using var dienst = new Testdienst(db);
        var admin = dienst.Admin;
        await dienst.Senden($"{Pfad}/sperren");

        await Problem.Pruefen(await admin.PostAsJsonAsync($"{Pfad}/entsperren", new { }, Abbruch),
            HttpStatusCode.Conflict, "ekey_nicht_beim_fsr");
        Assert.Equal(HttpStatusCode.OK, (await admin.PostAsync($"{Pfad}/zuruecknehmen", null, Abbruch)).StatusCode);
        Assert.Equal("FSR|gesperrt", await db.KeyStand());
        await Problem.Pruefen(await admin.PostAsync($"{Pfad}/zuruecknehmen", null, Abbruch),
            HttpStatusCode.Conflict, "ekey_bereits_beim_fsr");
        Assert.Equal(HttpStatusCode.OK,
            (await admin.PostAsJsonAsync($"{Pfad}/entsperren", new { notiz = "geprüft" }, Abbruch)).StatusCode);

        Assert.Equal(["TESTKEY1|FSR|funktioniert|STUD|geprüft"], await db.Zeilen("SELECT * FROM ekey"));
        Assert.Equal(["sperrung", "gesperrt_zurueckgenommen", "entsperrung"], await Arten(db));
        Assert.Equal(["A-Ekey-1|15|0|1000001"], await db.Ausgaben());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    [Theory]
    [InlineData("entsperren")]
    [InlineData("zuruecknehmen")]
    public async Task Nur_gesperrte_Keys_lassen_sich_entsperren_oder_so_zuruecknehmen(string aktion)
    {
        var db = await MitKey();
        await db.Ausleihen();
        await using var dienst = new Testdienst(db);

        await Problem.Pruefen(await dienst.Admin.PostAsJsonAsync($"{Pfad}/{aktion}", new { }, Abbruch),
            HttpStatusCode.Conflict, "ekey_nicht_gesperrt");

        Assert.Equal("Student|funktioniert", await db.KeyStand());
        Assert.Equal(1, await db.OffeneAusleihen());
    }

    [Theory]
    [InlineData("INSERT INTO ekey VALUES ('X', 'verloren', 'funktioniert', 'STUD')")]
    [InlineData("INSERT INTO ekey VALUES ('X', 'Student', 'funktioniert', 'STUD')")]
    [InlineData("INSERT INTO ekey VALUES ('X', 'FSR', 'funktioniert', 'STUD'); INSERT INTO ausleihe (matrnr, ekeyid, beginn) VALUES (1000001, 'X', now()); UPDATE ekey SET besitzer = 'FSR'")]
    public async Task Widerspruechlicher_Bestand_wird_beim_Sperren_gemeldet(string vorgeschichte)
    {
        var db = await MitKey();
        await db.Sql(vorgeschichte);
        await using var dienst = new Testdienst(db);

        await Problem.Pruefen(
            await dienst.Senden("/api/ekeys/X/sperren"), HttpStatusCode.Conflict, "bestand_widerspruechlich");

        Assert.Empty(await db.Ausgaben());
        Assert.Empty(await db.Vorgaenge());
    }

    [Theory]
    [InlineData("PUT", "")]
    [InlineData("DELETE", "")]
    [InlineData("POST", "/sperren")]
    [InlineData("POST", "/entsperren")]
    [InlineData("POST", "/zuruecknehmen")]
    public async Task Unbekannter_Key_liefert_404(string methode, string aktion)
    {
        await using var dienst = new Testdienst(await server.Migriert.NeueDatenbank());
        using var anfrage = new HttpRequestMessage(new HttpMethod(methode), $"/api/ekeys/FEHLT{aktion}")
        {
            Content = JsonContent.Create(new { berechtigung = "STUD" }),
        };

        await Problem.Pruefen(
            await dienst.Admin.SendAsync(anfrage, Abbruch), HttpStatusCode.NotFound, "ekey_unbekannt");
    }

    [Fact]
    public async Task Gleichzeitiges_Sperren_und_Zurueckgeben_bucht_genau_einmal()
    {
        var db = await MitKey();
        await db.Ausleihen();
        await using var dienst = new Testdienst(db);

        var codes = await Task.WhenAll(new[] { "ekeys/TESTKEY1/sperren", "ausleihen/1/rueckgabe", "ekeys/TESTKEY1/sperren" }
            .Select(async pfad => (await dienst.Senden($"/api/{pfad}")).StatusCode));

        Assert.DoesNotContain(HttpStatusCode.InternalServerError, codes);
        Assert.Single(await db.Ausgaben());
        Assert.Equal(0, await db.OffeneAusleihen());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    /// <summary>Issue 82: Die Rückmeldung kennt nur Mailadressen.</summary>
    [Fact]
    public async Task Ueber_Mailadressen_gefundene_Keys_lassen_sich_sperren()
    {
        var db = await MitKey();
        await db.Sql("INSERT INTO ekey VALUES ('ZWEITER', 'FSR', 'funktioniert', 'STUD')");
        await db.Ausleihen();
        await db.Sql("INSERT INTO ausleihe (matrnr, ekeyid, beginn) VALUES (1000002, 'ZWEITER', now())");
        await using var dienst = new Testdienst(db);

        var antwort = await dienst.Senden(
            "/api/ausleihen/suche", new { emails = new[] { "Erika@example.org", "max@example.org", "fehlt@example.org" } });
        foreach (var ausleihe in (await antwort.Content.ReadFromJsonAsync<JsonElement>(Abbruch)).EnumerateArray())
        {
            var gesperrt = await dienst.Senden($"/api/ekeys/{ausleihe.GetProperty("ekeyId").GetString()}/sperren");
            Assert.Equal(HttpStatusCode.OK, gesperrt.StatusCode);
        }

        Assert.Equal(["TESTKEY1|gesperrt", "ZWEITER|gesperrt"], await db.Zeilen("SELECT ekeyid, zustand FROM ekey ORDER BY 1"));
        Assert.Equal(["A-Ekey-1|15|0|1000001", "A-Ekey-2|15|0|1000002"], await db.Ausgaben());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    private async Task<TestDatenbank> MitKey() => await (await server.Migriert.NeueDatenbank()).MitKey();

    private static async Task<IEnumerable<string>> Arten(TestDatenbank db) =>
        (await db.Vorgaenge()).Select(vorgang => vorgang.Split('|')[0]);
}
