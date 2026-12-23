namespace EKeyManager.Datenbank.Tests;

/// <summary>
/// Buchungen aus Abschnitt 5 des Umbauplans. Die Kasse wertet diese Werte aus.
/// Diese Tests nie anpassen, damit sie grün werden.
/// </summary>
public class PfandbuchungTests(PostgresServer server)
{
    [Fact]
    public async Task Ausleihe_bucht_das_Pfand_als_Einnahme()
    {
        var db = await (await server.NeueDatenbank()).MitKey();

        await db.Ausleihen();

        Assert.Equal(["E-Ekey-1|4|25|1000001"], await db.Einnahmen());
        Assert.Empty(await db.Ausgaben());
        Assert.Equal("Student|funktioniert", await db.KeyStand());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    [Theory]
    [InlineData("funktioniert")]
    [InlineData("defekt")]
    public async Task Rueckgabe_zahlt_das_Pfand_aus(string zustand)
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();
        await db.Sql($"UPDATE ekey SET zustand = '{zustand}'");

        await db.Zurueckgeben();

        Assert.Equal(["A-Ekey-1|15|25|1000001"], await db.Ausgaben());
        Assert.Equal($"FSR|{zustand}", await db.KeyStand());
        Assert.Equal(0, await db.OffeneAusleihen());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Sperrung_behaelt_das_Pfand_ein_und_beendet_die_Ausleihe()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();

        await db.Sperren();

        Assert.Equal(["A-Ekey-1|15|0|1000001"], await db.Ausgaben());
        Assert.Equal("Student|gesperrt", await db.KeyStand());
        Assert.Equal(0, await db.OffeneAusleihen());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Gebucht_wird_das_Pfand_der_Ausleihe_nicht_ein_fester_Betrag()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Sql($"INSERT INTO ausleihe (matrnr, ekeyid, beginn, pfand) VALUES (1000001, '{TestDatenbank.Key}', now(), 10)");

        await db.Zurueckgeben();

        Assert.Equal(["E-Ekey-1|4|10|1000001"], await db.Einnahmen());
        Assert.Equal(["A-Ekey-1|15|10|1000001"], await db.Ausgaben());
    }

    [Fact]
    public async Task Doppelte_Rueckgabe_zahlt_nur_einmal_aus()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();

        await db.Zurueckgeben();
        await db.Zurueckgeben();

        Assert.Equal(["A-Ekey-1|15|25|1000001"], await db.Ausgaben());
    }

    [Fact]
    public async Task Nach_einer_Sperrung_zahlt_keine_Rueckgabe_mehr_aus()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();
        await db.Sperren();

        await db.Zurueckgeben();

        Assert.Equal(["A-Ekey-1|15|0|1000001"], await db.Ausgaben());
    }

    [Fact]
    public async Task Sperrung_eines_Keys_beim_FSR_bucht_nichts()
    {
        var db = await (await server.NeueDatenbank()).MitKey();

        await db.Sperren();

        Assert.Empty(await db.Ausgaben());
        Assert.Equal("FSR|gesperrt", await db.KeyStand());
    }

    [Fact]
    public async Task Ganzer_Lebenslauf_eines_Keys_bleibt_widerspruchsfrei()
    {
        var db = await (await server.NeueDatenbank()).MitKey();

        await db.Ausleihen();
        await db.Zurueckgeben();
        await db.Ausleihen(TestDatenbank.AndererStudent);
        await db.Sperren();
        await db.GesperrtenZuruecknehmen();
        await db.Entsperren();
        await db.Ausleihen();

        Assert.Equal(
            ["E-Ekey-1|4|25|1000001", "E-Ekey-2|4|25|1000002", "E-Ekey-3|4|25|1000001"], await db.Einnahmen());
        Assert.Equal(["A-Ekey-1|15|25|1000001", "A-Ekey-2|15|0|1000002"], await db.Ausgaben());
        Assert.Equal("Student|funktioniert", await db.KeyStand());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Scheitert_die_Buchung_bleibt_auch_die_Ausleihe_aus()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Sql("""INSERT INTO "Einnahmen" VALUES ('E-Ekey-1', 4, 'belegt', 25, 0, NULL, now(), now(), NULL)""");

        await TestDatenbank.AbgelehntMit("23505", () => db.Ausleihen());

        Assert.Empty(await db.Zeilen("SELECT 1 FROM ausleihe"));
        Assert.Equal("FSR|funktioniert", await db.KeyStand());
    }

    [Fact]
    public async Task Scheitert_die_Auszahlung_bleibt_die_Ausleihe_offen()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();
        await db.Sql("""INSERT INTO "Ausgaben" VALUES ('A-Ekey-1', 15, 'belegt', 25, 0, NULL, now(), now(), NULL, 0)""");

        await TestDatenbank.AbgelehntMit("23505", () => db.Zurueckgeben());

        Assert.Equal(1, await db.OffeneAusleihen());
        Assert.Equal("Student|funktioniert", await db.KeyStand());
    }
}
