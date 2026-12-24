using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using EKeyManager.Backend.Tests;

namespace EKeyManager.Datenbank.Tests;

/// <summary>Ausleihe und Rückgabe über die API. Der Dienst arbeitet dabei mit seiner eingeschränkten Rolle.</summary>
public class AusleiheTests(PostgresServer server)
{
    private const int NeuerStudent = 1000003;

    private static CancellationToken Abbruch => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Ausleihe_legt_Student_Ausleihe_Buchung_und_Protokoll_an()
    {
        var db = await MitKey();
        await using var dienst = new Testdienst(db);

        var antwort = await dienst.Senden("/api/ausleihen", Auftrag());

        Assert.Equal(HttpStatusCode.Created, antwort.StatusCode);
        var ausleihe = await antwort.Content.ReadFromJsonAsync<JsonElement>(Abbruch);
        Assert.Equal(1, ausleihe.GetProperty("ausleihNr").GetInt32());
        Assert.Equal(25, ausleihe.GetProperty("pfand").GetInt32());
        Assert.Equal(["1000003|Zoë Ána|O'Neill-Müller|zoe.mueller000@stud.fh-dortmund.de"],
            await db.Zeilen("SELECT * FROM student WHERE matrnr = 1000003"));
        Assert.Equal(["E-Ekey-1|4|25|1000003"], await db.Einnahmen());
        Assert.Equal("Student|funktioniert", await db.KeyStand());
        Assert.Equal(["ausleihe|TESTKEY1|1|testkennung|Test Mitglied"], await db.Vorgaenge());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Pfand_Beginn_und_Ende_aus_dem_Browser_werden_ignoriert()
    {
        var db = await MitKey();
        await using var dienst = new Testdienst(db);
        var auftrag = Auftrag();
        auftrag["pfand"] = 1;
        auftrag["beginn"] = "2000-01-01T00:00:00Z";
        auftrag["ende"] = "2000-01-02T00:00:00Z";

        Assert.Equal(HttpStatusCode.Created, (await dienst.Senden("/api/ausleihen", auftrag)).StatusCode);

        Assert.Equal(["25|True|True"],
            await db.Zeilen("SELECT pfand, ende IS NULL, beginn > now() - interval '1 minute' FROM ausleihe"));
    }

    [Theory]
    [InlineData("FSR", "defekt", "ekey_nicht_nutzbar")]
    [InlineData("FSR", "gesperrt", "ekey_nicht_nutzbar")]
    [InlineData("verloren", "funktioniert", "ekey_nicht_beim_fsr")]
    [InlineData("Student", "funktioniert", "ekey_nicht_beim_fsr")]
    public async Task Nicht_verfuegbarer_Key_wird_abgelehnt(string besitzer, string zustand, string code)
    {
        var db = await (await server.Migriert.NeueDatenbank()).MitKey(besitzer, zustand);
        await using var dienst = new Testdienst(db);

        await Problem.Pruefen(await dienst.Senden("/api/ausleihen", Auftrag()), HttpStatusCode.Conflict, code);

        await NichtsGeschehen(db);
    }

    [Fact]
    public async Task Unbekannter_Key_legt_auch_keinen_Studenten_an()
    {
        var db = await MitKey();
        await using var dienst = new Testdienst(db);
        var auftrag = Auftrag();
        auftrag["ekeyId"] = "FEHLT";

        await Problem.Pruefen(await dienst.Senden("/api/ausleihen", auftrag), HttpStatusCode.NotFound, "ekey_unbekannt");

        await NichtsGeschehen(db);
    }

    [Fact]
    public async Task Wer_schon_einen_Key_hat_bekommt_keinen_zweiten()
    {
        var db = await MitKey();
        await db.Sql("INSERT INTO ekey VALUES ('ZWEITER', 'FSR', 'funktioniert', 'STUD')");
        await using var dienst = new Testdienst(db);
        await dienst.Senden("/api/ausleihen", Auftrag());
        var zweiter = Auftrag();
        zweiter["ekeyId"] = "ZWEITER";

        await Problem.Pruefen(
            await dienst.Senden("/api/ausleihen", zweiter), HttpStatusCode.Conflict, "student_hat_ausleihe");

        Assert.Equal(1, await db.OffeneAusleihen());
    }

    [Fact]
    public async Task Abweichende_Stammdaten_werden_nur_auf_ausdruecklichen_Wunsch_ersetzt()
    {
        var db = await MitKey();
        await using var dienst = new Testdienst(db);
        var auftrag = Auftrag(TestDatenbank.Student);

        await Problem.Pruefen(
            await dienst.Senden("/api/ausleihen", auftrag), HttpStatusCode.Conflict, "student_weicht_ab");
        Assert.Equal(["Erika"], await db.Zeilen("SELECT vorname FROM student WHERE matrnr = 1000001"));
        await NichtsGeschehen(db);

        auftrag["stammdatenErsetzen"] = true;
        Assert.Equal(HttpStatusCode.Created, (await dienst.Senden("/api/ausleihen", auftrag)).StatusCode);
        Assert.Equal(["Zoë Ána"], await db.Zeilen("SELECT vorname FROM student WHERE matrnr = 1000001"));
        Assert.Equal(["student_geaendert", "ausleihe"], (await db.Vorgaenge()).Select(v => v.Split('|')[0]));
    }

    [Fact]
    public async Task Bekannter_Student_mit_gleichen_Daten_leiht_erneut_aus()
    {
        var db = await MitKey();
        await using var dienst = new Testdienst(db);
        await dienst.Senden("/api/ausleihen", Auftrag());
        await dienst.Senden("/api/ausleihen/1/rueckgabe");
        var auftrag = Auftrag();
        auftrag["student"]!["email"] = " Zoe.Mueller000@stud.fh-dortmund.de ";

        Assert.Equal(HttpStatusCode.Created, (await dienst.Senden("/api/ausleihen", auftrag)).StatusCode);

        Assert.Equal(["ausleihe", "rueckgabe", "ausleihe"], (await db.Vorgaenge()).Select(v => v.Split('|')[0]));
        Assert.Empty(await db.Konsistenzpruefung());
    }

    [Theory]
    [InlineData("matrikelnummer", "999999")]
    [InlineData("matrikelnummer", "10000000")]
    [InlineData("matrikelnummer", "\"1000003\"")]
    [InlineData("matrikelnummer", "null")]
    [InlineData("vorname", "\" \"")]
    [InlineData("nachname", "null")]
    [InlineData("nachname", "\"Mit\\u0000Nullzeichen\"")]
    [InlineData("email", "\"zoe@example.org\"")]
    [InlineData("email", "\"zoe@example.org@stud.fh-dortmund.de\"")]
    public async Task Ungueltige_Angaben_liefern_400_und_aendern_nichts(string feld, string wert)
    {
        var db = await MitKey();
        await using var dienst = new Testdienst(db);
        var auftrag = Auftrag();
        auftrag["student"]![feld] = JsonNode.Parse(wert);

        await Problem.Pruefen(await dienst.Senden("/api/ausleihen", auftrag), HttpStatusCode.BadRequest, "bad_request");

        await NichtsGeschehen(db);
    }

    [Fact]
    public async Task Scheitert_die_Buchung_bleibt_nichts_zurueck()
    {
        var db = await MitKey();
        await db.Sql("""INSERT INTO "Einnahmen" VALUES ('E-Ekey-1', 4, 'belegt', 25, 0, NULL, now(), now(), '')""");
        await using var dienst = new Testdienst(db);

        // Kein 409: Eine belegte Buchungsnummer ist ein Datenfehler und gehört ins Protokoll.
        await Problem.Pruefen(
            await dienst.Senden("/api/ausleihen", Auftrag()), HttpStatusCode.InternalServerError, "internal_error");

        Assert.Empty(await db.Zeilen("SELECT 1 FROM ausleihe"));
        Assert.Empty(await db.Zeilen("SELECT 1 FROM student WHERE matrnr = 1000003"));
        Assert.Empty(await db.Vorgaenge());
    }

    [Theory]
    [InlineData("funktioniert")]
    [InlineData("defekt")]
    public async Task Rueckgabe_zahlt_das_Pfand_aus_und_steht_im_Protokoll(string zustand)
    {
        var db = await MitKey();
        await db.Ausleihen();
        await db.Sql($"UPDATE ekey SET zustand = '{zustand}'");
        await using var dienst = new Testdienst(db);

        var antwort = await dienst.Senden("/api/ausleihen/1/rueckgabe");

        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        var ausleihe = await antwort.Content.ReadFromJsonAsync<JsonElement>(Abbruch);
        Assert.Equal(JsonValueKind.String, ausleihe.GetProperty("ende").ValueKind);
        Assert.Equal(["A-Ekey-1|15|25|1000001"], await db.Ausgaben());
        Assert.Equal($"FSR|{zustand}", await db.KeyStand());
        Assert.Equal(["rueckgabe|TESTKEY1|1|testkennung|Test Mitglied"], await db.Vorgaenge());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Alte_Ausleihnummer_beendet_nicht_die_Ausleihe_des_Naechsten()
    {
        var db = await MitKey();
        await db.Ausleihen();
        await db.Zurueckgeben();
        await db.Ausleihen(TestDatenbank.AndererStudent);
        await using var dienst = new Testdienst(db);

        await Problem.Pruefen(
            await dienst.Senden("/api/ausleihen/1/rueckgabe"), HttpStatusCode.Conflict, "ausleihe_beendet");

        Assert.Equal(1, await db.OffeneAusleihen());
        Assert.Single(await db.Ausgaben());
    }

    [Fact]
    public async Task Unbekannte_Ausleihe_liefert_404()
    {
        await using var dienst = new Testdienst(await MitKey());

        await Problem.Pruefen(
            await dienst.Senden("/api/ausleihen/99/rueckgabe"), HttpStatusCode.NotFound, "ausleihe_unbekannt");
    }

    [Theory]
    [InlineData("UPDATE ekey SET besitzer = 'FSR'")]
    [InlineData("UPDATE ekey SET zustand = 'gesperrt'")]
    [InlineData("UPDATE ausleihe SET ekeyid = NULL")]
    public async Task Widerspruechlicher_Bestand_wird_gemeldet_statt_ohne_Auszahlung_beendet(string eingriff)
    {
        var db = await MitKey();
        await db.Ausleihen();
        await db.Sql(eingriff);
        await using var dienst = new Testdienst(db);

        await Problem.Pruefen(
            await dienst.Senden("/api/ausleihen/1/rueckgabe"), HttpStatusCode.Conflict, "bestand_widerspruechlich");

        Assert.Equal(1, await db.OffeneAusleihen());
        Assert.Empty(await db.Ausgaben());
    }

    [Fact]
    public async Task Gleichzeitige_Ausleihen_desselben_Keys_gelingen_genau_einmal()
    {
        var db = await MitKey();
        await using var dienst = new Testdienst(db);

        var codes = await Task.WhenAll(Enumerable.Range(0, 4).Select(async i =>
            (await dienst.Senden("/api/ausleihen", Auftrag(NeuerStudent + i))).StatusCode));

        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict, HttpStatusCode.Conflict, HttpStatusCode.Conflict],
            codes.Order());
        Assert.Single(await db.Einnahmen());
        Assert.Single(await db.Vorgaenge());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    [Theory]
    [InlineData(NeuerStudent)]
    [InlineData(TestDatenbank.Student)]
    public async Task Gleichzeitige_Ausleihen_desselben_Studenten_gelingen_genau_einmal(int matrikelnummer)
    {
        var db = await MitKey();
        await db.Sql("INSERT INTO ekey SELECT 'KEY' || i, 'FSR', 'funktioniert', 'STUD' FROM generate_series(1, 4) i");
        await using var dienst = new Testdienst(db);

        var codes = await Task.WhenAll(Enumerable.Range(1, 4).Select(async i =>
        {
            var auftrag = Auftrag(matrikelnummer);
            auftrag["ekeyId"] = $"KEY{i}";
            auftrag["stammdatenErsetzen"] = true;
            return (await dienst.Senden("/api/ausleihen", auftrag)).StatusCode;
        }));

        Assert.Equal(1, codes.Count(code => code == HttpStatusCode.Created));
        Assert.Equal(3, codes.Count(code => code == HttpStatusCode.Conflict));
        Assert.Equal(1, await db.OffeneAusleihen());
    }

    [Fact]
    public async Task Gleichzeitige_Rueckgaben_zahlen_genau_einmal_aus()
    {
        var db = await MitKey();
        await db.Ausleihen();
        await using var dienst = new Testdienst(db);

        var codes = await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ =>
            (await dienst.Senden("/api/ausleihen/1/rueckgabe")).StatusCode));

        Assert.Equal(1, codes.Count(code => code == HttpStatusCode.OK));
        Assert.Equal(3, codes.Count(code => code == HttpStatusCode.Conflict));
        Assert.Single(await db.Ausgaben());
        Assert.Single(await db.Vorgaenge());
    }

    [Fact]
    public async Task Verlauf_eines_Keys_nennt_die_Bearbeiter()
    {
        var db = await MitKey();
        await using var dienst = new Testdienst(db);
        await dienst.Senden("/api/ausleihen", Auftrag());
        await dienst.Senden("/api/ausleihen/1/rueckgabe");

        var vorgaenge = (await dienst.Lesen("/api/ekeys/TESTKEY1")).GetProperty("vorgaenge").EnumerateArray();

        Assert.Equal(["rueckgabe von Test Mitglied", "ausleihe von Test Mitglied"], vorgaenge.Select(
            v => $"{v.GetProperty("art").GetString()} von {v.GetProperty("benutzerName").GetString()}"));
    }

    private async Task<TestDatenbank> MitKey() => await (await server.Migriert.NeueDatenbank()).MitKey();

    private static JsonObject Auftrag(int matrikelnummer = NeuerStudent) => new()
    {
        ["ekeyId"] = TestDatenbank.Key,
        ["student"] = new JsonObject
        {
            ["matrikelnummer"] = matrikelnummer,
            ["vorname"] = " Zoë Ána ",
            ["nachname"] = "O'Neill-Müller",
            ["email"] = "zoe.mueller000@stud.fh-dortmund.de",
        },
        ["hatStudienbescheinigung"] = true,
    };

    private static async Task NichtsGeschehen(TestDatenbank db)
    {
        Assert.Empty(await db.Zeilen("SELECT 1 FROM ausleihe"));
        Assert.Empty(await db.Zeilen("SELECT 1 FROM student WHERE matrnr = 1000003"));
        Assert.Empty(await db.Einnahmen());
        Assert.Empty(await db.Vorgaenge());
    }
}
