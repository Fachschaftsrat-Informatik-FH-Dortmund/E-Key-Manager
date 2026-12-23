namespace EKeyManager.Datenbank.Tests;

/// <summary>Zwei Personen am Tresen bearbeiten denselben Key im selben Moment.</summary>
public class GleichzeitigkeitTests(PostgresServer server)
{
    /// <summary>Für die Migration in PR 3 vorgesehen: höchstens eine offene Ausleihe je E-Key.</summary>
    private const string EineOffeneAusleihe =
        "CREATE UNIQUE INDEX ausleihe_eine_offene_je_ekey ON ausleihe (ekeyid) WHERE ende IS NULL";

    [Fact]
    public async Task Ohne_Index_verleihen_zwei_gleichzeitig_denselben_Key()
    {
        var db = await (await server.NeueDatenbank()).MitKey();

        await Gleichzeitig(db, TestDatenbank.AusleiheSql(), TestDatenbank.AusleiheSql(TestDatenbank.AndererStudent));

        Assert.Equal(2, (await db.Einnahmen()).Length);
        Assert.Equal(["mehrere_offene_ausleihen|TESTKEY1"], await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Mit_Index_gewinnt_genau_eine_Ausleihe()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Sql(EineOffeneAusleihe);

        await TestDatenbank.AbgelehntMit("23505", () => Gleichzeitig(
            db, TestDatenbank.AusleiheSql(), TestDatenbank.AusleiheSql(TestDatenbank.AndererStudent)));

        Assert.Equal(["E-Ekey-1|4|25|1000001"], await db.Einnahmen());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Index_stoert_die_heutigen_Ablaeufe_nicht()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Sql(EineOffeneAusleihe);

        await db.Ausleihen();
        await db.Zurueckgeben();
        await db.Ausleihen(TestDatenbank.AndererStudent);
        await db.Sperren();
        await db.GesperrtenZuruecknehmen();
        await db.Entsperren();
        await db.Ausleihen();

        Assert.Equal(1, await db.OffeneAusleihen());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    [Theory]
    [InlineData("SELECT keyzurueckgeben('TESTKEY1')", "SELECT keyzurueckgeben('TESTKEY1')", "A-Ekey-1|15|25|1000001")]
    [InlineData("SELECT keysperren('TESTKEY1')", "SELECT keyzurueckgeben('TESTKEY1')", "A-Ekey-1|15|0|1000001")]
    [InlineData("SELECT keyzurueckgeben('TESTKEY1')", "SELECT keysperren('TESTKEY1')", "A-Ekey-1|15|25|1000001")]
    public async Task Gleichzeitige_Rueckgabe_und_Sperrung_buchen_nur_einmal(string erste, string zweite, string buchung)
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();

        await TestDatenbank.AbgelehntMit("23505", () => Gleichzeitig(db, erste, zweite));

        Assert.Equal([buchung], await db.Ausgaben());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    /// <summary>
    /// Startet den zweiten Vorgang, während der erste noch nicht abgeschlossen ist. Wartet, bis
    /// er an einer Sperre hängt, damit die Überschneidung sicher ist und nicht vom Zufall abhängt.
    /// </summary>
    private static async Task Gleichzeitig(TestDatenbank db, string erste, string zweite)
    {
        await using var a = await db.Oeffnen();
        await using var b = await db.Oeffnen();
        await TestDatenbank.Sql(a, "BEGIN");
        await TestDatenbank.Sql(a, erste);

        var wartend = TestDatenbank.Sql(b, zweite);
        for (var versuch = 0; ; versuch++)
        {
            var gesperrt = await db.Zeilen(
                $"SELECT 1 FROM pg_stat_activity WHERE pid = {b.ProcessID} AND wait_event_type = 'Lock'");
            if (gesperrt.Length > 0)
            {
                break;
            }

            Assert.False(wartend.IsCompleted, "Der zweite Vorgang lief durch, ohne auf den ersten zu warten.");
            Assert.True(versuch < 200, "Der zweite Vorgang erreichte keine Sperre.");
            await Task.Delay(25, TestContext.Current.CancellationToken);
        }

        await TestDatenbank.Sql(a, "COMMIT");
        await wartend;
    }
}
