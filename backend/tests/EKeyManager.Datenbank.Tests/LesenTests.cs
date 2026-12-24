using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EKeyManager.Backend.Tests;

namespace EKeyManager.Datenbank.Tests;

public class LesenTests(PostgresServer server)
{
    private static CancellationToken Abbruch => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Bestand_nennt_alle_Keys_in_den_Schreibweisen_der_Datenbank()
    {
        var db = await (await server.Migriert.NeueDatenbank()).MitKey();
        await db.Sql("""
            INSERT INTO ekey VALUES ('A1', 'verloren', 'gesperrt', 'FSRF', 'Notiz'), ('Z1', 'Student', 'defekt', 'FSR', NULL)
            """);
        await using var dienst = new Testdienst(db);

        var keys = (await dienst.Lesen("/api/ekeys")).EnumerateArray().Select(Kurz);

        Assert.Equal(
            ["A1|verloren|gesperrt|FSRF|Notiz", "TESTKEY1|FSR|funktioniert|STUD|", "Z1|Student|defekt|FSR|"], keys);
    }

    [Fact]
    public async Task Ein_Key_zeigt_seinen_Verlauf_mit_der_neuesten_Ausleihe_zuerst()
    {
        var db = await (await server.Migriert.NeueDatenbank()).MitKey();
        await db.Ausleihen();
        await db.Zurueckgeben();
        await db.Ausleihen(TestDatenbank.AndererStudent);
        await using var dienst = new Testdienst(db);

        var key = await dienst.Lesen($"/api/ekeys/{TestDatenbank.Key}");

        Assert.Equal("TESTKEY1|Student|funktioniert|STUD|", Kurz(key.GetProperty("ekey")));
        var verlauf = key.GetProperty("ausleihen");
        Assert.Equal([2, 1], Nummern(verlauf));
        Assert.Equal(JsonValueKind.Null, verlauf[0].GetProperty("ende").ValueKind);
        Assert.Equal(25, verlauf[1].GetProperty("pfand").GetInt32());
        Assert.Equal("Erika", verlauf[1].GetProperty("student").GetProperty("vorname").GetString());
    }

    [Fact]
    public async Task Unbekannter_Key_liefert_404()
    {
        await using var dienst = new Testdienst(await server.Migriert.NeueDatenbank());

        await Problem.Pruefen(
            await dienst.Ausgabe.GetAsync("/api/ekeys/FEHLT", Abbruch), HttpStatusCode.NotFound, "ekey_unbekannt");
    }

    [Fact]
    public async Task Ausleihen_zeigen_nur_offene_solange_niemand_alle_verlangt()
    {
        await using var dienst = new Testdienst(await MitZweiAusleihen());

        Assert.Equal(new[] { 2 }, Nummern(await dienst.Lesen("/api/ausleihen")));
        Assert.Equal(new[] { 2, 1 }, Nummern(await dienst.Lesen("/api/ausleihen?alle=true")));
    }

    [Theory]
    [InlineData("""{"matrikelnummer":1000001}""")]
    [InlineData("""{"matrikelnummer":1000001,"alle":true}""", 1)]
    [InlineData("""{"matrikelnummer":1000002}""", 2)]
    [InlineData("""{"matrikelnummer":1000009,"alle":true}""")]
    [InlineData("""{"emails":[" MAX@example.org "]}""", 2)]
    [InlineData("""{"emails":["max@example.org","erika@example.org","fehlt@example.org"],"alle":true}""", 2, 1)]
    [InlineData("""{"emails":["max@example"],"alle":true}""")]
    [InlineData("""{"emails":["%"],"alle":true}""")]
    public async Task Suche_findet_nach_Matrikelnummer_oder_Mailadresse(string suche, params int[] erwartet)
    {
        await using var dienst = new Testdienst(await MitZweiAusleihen());

        var antwort = await dienst.Ausgabe.PostAsync("/api/ausleihen/suche", Json(suche), Abbruch);

        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        Assert.Equal(erwartet, Nummern(await antwort.Content.ReadFromJsonAsync<JsonElement>(Abbruch)));
    }

    [Theory]
    [InlineData("{}", "suche_ungueltig")]
    [InlineData("""{"emails":[]}""", "suche_ungueltig")]
    [InlineData("""{"emails":[" ",null]}""", "suche_ungueltig")]
    [InlineData("""{"matrikelnummer":1000001,"emails":["max@example.org"]}""", "suche_ungueltig")]
    [InlineData("""{"matrikelnummer":"abc"}""", "bad_request")]
    [InlineData("""{"matrikelnummer":99999999999}""", "bad_request")]
    [InlineData("""{"emails":["\u0000"]}""", "bad_request")]
    [InlineData("null", "bad_request")]
    [InlineData("{", "bad_request")]
    public async Task Ungueltige_Suche_liefert_400_ohne_die_Eingabe_zu_wiederholen(string suche, string code)
    {
        await using var dienst = new Testdienst(await server.Migriert.NeueDatenbank());

        var antwort = await dienst.Ausgabe.PostAsync("/api/ausleihen/suche", Json(suche), Abbruch);

        var inhalt = await Problem.Pruefen(antwort, HttpStatusCode.BadRequest, code);
        Assert.DoesNotContain("max@example.org", inhalt.GetRawText());
    }

    [Fact]
    public async Task Altdaten_ohne_Key_stoeren_die_Uebersicht_nicht()
    {
        var db = await (await server.Migriert.NeueDatenbank()).MitKey();
        await db.Sql("INSERT INTO ausleihe (matrnr, ekeyid, beginn, pfand) VALUES (1000001, NULL, now(), NULL)");
        await using var dienst = new Testdienst(db);

        Assert.Equal(new[] { 1 }, Nummern(await dienst.Lesen("/api/ausleihen")));
    }

    private async Task<TestDatenbank> MitZweiAusleihen()
    {
        var db = await (await server.Migriert.NeueDatenbank()).MitKey();
        await db.Ausleihen();
        await db.Zurueckgeben();
        await db.Ausleihen(TestDatenbank.AndererStudent);
        return db;
    }

    private static StringContent Json(string inhalt) => new(inhalt, null, "application/json");

    private static int[] Nummern(JsonElement ausleihen) =>
        [.. ausleihen.EnumerateArray().Select(a => a.GetProperty("ausleihNr").GetInt32())];

    private static string Kurz(JsonElement key) => string.Join('|',
        new[] { "ekeyId", "besitzer", "zustand", "berechtigung", "notiz" }.Select(name => key.GetProperty(name).GetString()));
}
