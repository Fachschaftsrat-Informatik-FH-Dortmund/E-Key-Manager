namespace EKeyManager.Datenbank.Tests;

/// <summary>
/// Was die Datenbank heute zulässt, obwohl es widersprüchliche Daten erzeugt. Die Tests
/// halten den Ist-Zustand fest und zeigen, dass die Konsistenzprüfung ihn findet. Trigger und
/// Funktionen bleiben bis zur Umstellung unverändert, verhindern muss das neue Backend diese
/// Fälle. Schließt eine Migration eine Lücke, wird der zugehörige Test umgedreht.
/// </summary>
public class BekannteLueckenTests(PostgresServer server)
{
    [Fact]
    public async Task Verliehener_Key_laesst_sich_ohne_Pfand_ein_zweites_Mal_verleihen()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();

        await db.Ausleihen(TestDatenbank.AndererStudent);

        Assert.Equal(2, await db.OffeneAusleihen());
        Assert.Single(await db.Einnahmen());
        Assert.Equal(["einnahme_fehlt|2", "mehrere_offene_ausleihen|TESTKEY1"], await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Zwei_offene_Ausleihen_blockieren_die_Rueckgabe()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();
        await db.Ausleihen(TestDatenbank.AndererStudent);

        // Beide bekämen dasselbe Ende, das verstößt gegen UNIQUE (ekeyid, ende).
        await TestDatenbank.AbgelehntMit("23505", () => db.Zurueckgeben());

        Assert.Equal(2, await db.OffeneAusleihen());
        Assert.Empty(await db.Ausgaben());
    }

    [Theory]
    [InlineData("defekt")]
    [InlineData("gesperrt")]
    public async Task Nicht_nutzbarer_Key_laesst_sich_verleihen(string zustand)
    {
        var db = await (await server.NeueDatenbank()).MitKey(zustand: zustand);

        await db.Ausleihen();

        Assert.Single(await db.Einnahmen());
        Assert.Equal($"Student|{zustand}", await db.KeyStand());
    }

    [Fact]
    public async Task Rueckgabe_eines_gesperrt_verliehenen_Keys_verschluckt_das_Pfand()
    {
        var db = await (await server.NeueDatenbank()).MitKey(zustand: "gesperrt");
        await db.Ausleihen();
        Assert.Equal(["verliehen_aber_gesperrt|1"], await db.Konsistenzpruefung());

        await db.Zurueckgeben();

        Assert.Empty(await db.Ausgaben());
        Assert.Equal(["ausgabe_fehlt|1"], await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Verlorener_Key_laesst_sich_ohne_Pfand_verleihen()
    {
        var db = await (await server.NeueDatenbank()).MitKey("verloren");

        await db.Ausleihen();

        Assert.Empty(await db.Einnahmen());
        Assert.Equal(["einnahme_fehlt|1"], await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Ende_per_Bearbeiten_umgeht_Auszahlung_und_blockiert_die_Rueckgabe()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();

        await db.Sql("UPDATE ausleihe SET ende = now()");

        Assert.Equal(["ausgabe_fehlt|1", "beim_studenten_ohne_ausleihe|TESTKEY1"], await db.Konsistenzpruefung());
        await TestDatenbank.AbgelehntMit("23502", () => db.Zurueckgeben());
    }

    [Fact]
    public async Task Ende_darf_vor_dem_Beginn_liegen()
    {
        var db = await (await server.NeueDatenbank()).MitKey();

        // Der Beginn kommt heute aus dem Browser, das Ende von der Datenbank.
        await db.Sql(TestDatenbank.AusleiheSql(beginn: "now() + interval '1 hour'"));
        await db.Zurueckgeben();

        Assert.Equal(["ende_vor_beginn|1"], await db.Konsistenzpruefung());
    }

    [Theory]
    [InlineData("NULL, 'TESTKEY1'", new[] { "ausleihe_ohne_key_oder_student|1" })]
    [InlineData("1000001, NULL", new[] { "ausleihe_ohne_key_oder_student|1", "einnahme_fehlt|1" })]
    public async Task Ausleihe_ohne_Student_oder_Key_ist_moeglich(string werte, string[] befund)
    {
        var db = await (await server.NeueDatenbank()).MitKey();

        await db.Sql($"INSERT INTO ausleihe (matrnr, ekeyid, beginn) VALUES ({werte}, now())");

        Assert.Equal(befund, await db.Konsistenzpruefung());
    }

    [Theory]
    [InlineData("keyzurueckgeben")]
    [InlineData("keysperren")]
    public async Task Unbekannter_Key_wird_als_Erfolg_gemeldet(string funktion)
    {
        var db = await server.NeueDatenbank();

        Assert.Equal(["FEHLT"], await db.Zeilen($"SELECT {funktion}('FEHLT')"));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public async Task Unsinnige_Matrikelnummern_sind_moeglich(string matrnr)
    {
        var db = await server.NeueDatenbank();

        await db.Sql($"INSERT INTO student VALUES ({matrnr}, '', '', '')");

        Assert.Single(await db.Zeilen("SELECT 1 FROM student"));
    }
}
