namespace EKeyManager.Datenbank.Tests;

/// <summary>Rechte aus <c>deploy/datenbankrolle.sql</c>. Dass sie genügen, zeigen die Tests der API.</summary>
public class DatenbankrolleTests(PostgresServer server)
{
    private const string KeinRecht = "42501";

    [Theory]
    [InlineData("""SELECT * FROM "Ausgaben" """)]
    [InlineData("""UPDATE "Ausgaben" SET "Betrag" = 0""")]
    [InlineData("""DELETE FROM "Ausgaben" """)]
    [InlineData("""SELECT * FROM "Einnahmen" """)]
    [InlineData("""UPDATE "Einnahmen" SET "Betrag" = 0""")]
    [InlineData("""DELETE FROM "Einnahmen" """)]
    [InlineData("UPDATE vorgang SET benutzer_name = 'x'")]
    [InlineData("DELETE FROM vorgang")]
    [InlineData("TRUNCATE vorgang")]
    [InlineData("DELETE FROM ausleihe")]
    [InlineData("DELETE FROM student")]
    [InlineData("CREATE TABLE fremd (id int)")]
    [InlineData("ALTER TABLE ekey ADD COLUMN fremd int")]
    [InlineData("DROP TRIGGER ausleihe ON ausleihe")]
    [InlineData("""SELECT * FROM "__EkeyMigrationsHistory" """)]
    public async Task Der_Dienst_darf_nicht(string sql)
    {
        var db = await server.Migriert.NeueDatenbank();

        await TestDatenbank.AbgelehntMit(KeinRecht, () => new TestDatenbank(db.Dienstverbindung).Sql(sql));
    }

    [Fact]
    public async Task Zweiter_Lauf_nimmt_zu_viel_vergebene_Rechte_zurueck()
    {
        var db = await server.Migriert.NeueDatenbank();
        await db.Sql("GRANT ALL ON ALL TABLES IN SCHEMA public TO ekey_dienst; GRANT CREATE ON SCHEMA public TO ekey_dienst");

        await db.Sql(await PostgresServer.Datei("datenbankrolle.sql"));

        var alsDienst = new TestDatenbank(db.Dienstverbindung);
        await TestDatenbank.AbgelehntMit(KeinRecht, () => alsDienst.Sql("""UPDATE "Ausgaben" SET "Betrag" = 0"""));
        await TestDatenbank.AbgelehntMit(KeinRecht, () => alsDienst.Sql("CREATE TABLE fremd (id int)"));
        await alsDienst.Sql("SELECT * FROM ekey");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Skript_warnt_wenn_jeder_Nutzer_Tabellen_anlegen_darf(bool jeder)
    {
        var db = await server.Migriert.NeueDatenbank();
        if (jeder)
        {
            // So war es bis PostgreSQL 14 voreingestellt.
            await db.Sql("GRANT CREATE ON SCHEMA public TO PUBLIC");
        }

        var meldungen = new List<string>();
        await using var verbindung = await db.Oeffnen();
        verbindung.Notice += (_, e) => meldungen.Add(e.Notice.MessageText);
        await TestDatenbank.Sql(verbindung, await PostgresServer.Datei("datenbankrolle.sql"));

        Assert.Equal(jeder, meldungen.Any(m => m.Contains("Tabellen anlegen")));
    }
}
