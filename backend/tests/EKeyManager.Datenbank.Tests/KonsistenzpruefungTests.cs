namespace EKeyManager.Datenbank.Tests;

/// <summary>Befunde, die nur durch Eingriffe an den Funktionen vorbei entstehen.</summary>
public class KonsistenzpruefungTests(PostgresServer server)
{
    [Theory]
    [InlineData("""UPDATE "Einnahmen" SET "Betrag" = 24""", "einnahme_weicht_vom_pfand_ab|1")]
    [InlineData("""DELETE FROM "Einnahmen" """, "einnahme_fehlt|1")]
    [InlineData("UPDATE ekey SET besitzer = 'FSR'", "verliehen_aber_beim_fsr|1")]
    [InlineData("""INSERT INTO "Ausgaben" VALUES ('A-Ekey-1', 15, '', 25, 0, '', now(), now(), '', 0)""",
        "ausgabe_trotz_offener_ausleihe|1")]
    [InlineData("""INSERT INTO "Ausgaben" VALUES ('A-Ekey-99', 15, '', 25, 0, '', now(), now(), '', 0)""",
        "buchung_ohne_ausleihe|A-Ekey-99")]
    public async Task Eingriff_bei_offener_Ausleihe_wird_gefunden(string eingriff, string befund)
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();

        await db.Sql(eingriff);

        Assert.Equal([befund], await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Falsche_Auszahlung_wird_gefunden()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();
        await db.Zurueckgeben();

        await db.Sql("""UPDATE "Ausgaben" SET "Betrag" = 50""");

        Assert.Equal(["ausgabe_weicht_vom_pfand_ab|1"], await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Fremde_Kassenbuchungen_stoeren_nicht()
    {
        var db = await server.NeueDatenbank();

        await db.Sql("""INSERT INTO "Einnahmen" VALUES ('E-Getraenke-1', 1, '', 3, 0, '', now(), now(), '')""");

        Assert.Empty(await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Pruefung_laeuft_auch_ohne_Schreibrecht()
    {
        var db = await (await server.NeueDatenbank()).MitKey();

        await using var verbindung = await db.Oeffnen();
        await TestDatenbank.Sql(verbindung, "SET default_transaction_read_only = on");
        await TestDatenbank.Sql(verbindung, await PostgresServer.Datei("konsistenzpruefung.sql"));
    }
}
