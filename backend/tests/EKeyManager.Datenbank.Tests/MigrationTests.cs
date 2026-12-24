using EKeyManager.Backend.Datenbank;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace EKeyManager.Datenbank.Tests;

public class MigrationTests(PostgresServer server)
{
    private const string Uebernahme = "BestandUebernehmen";

    private static CancellationToken Abbruch => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Uebernahme_aendert_weder_Schema_noch_Daten()
    {
        var db = await MitVerlauf();
        var (schema, daten) = (await Schema.Vollstaendig(db), await Schema.Daten(db));

        await MigrierenBis(db, Uebernahme);

        Assert.Equal(schema, await Schema.Vollstaendig(db));
        Assert.Equal(daten, await Schema.Daten(db));
    }

    [Fact]
    public async Task Alle_Migrationen_zusammen_ergaenzen_nur_Index_und_Protokoll()
    {
        var db = await MitVerlauf();
        var (schema, daten) = (await Schema.Vollstaendig(db), await Schema.Daten(db));

        await db.Migrieren();

        var danach = await Schema.Vollstaendig(db);
        Assert.Equal([Schema.Index], danach.Except(schema).Where(zeile => !zeile.Contains("vorgang")));
        Assert.Empty(schema.Except(danach));
        Assert.Equal(daten, await Schema.Daten(db));
    }

    [Fact]
    public async Task Migrationstabelle_der_Kasse_bleibt_unberuehrt()
    {
        var db = await server.NeueDatenbank();
        await db.Sql("""
            CREATE TABLE "__EFMigrationsHistory" ("MigrationId" varchar(150) PRIMARY KEY, "ProductVersion" varchar(32) NOT NULL);
            INSERT INTO "__EFMigrationsHistory" VALUES ('20250101000000_Kasse', '9.0.0')
            """);

        await db.Migrieren();

        Assert.Equal(["20250101000000_Kasse|9.0.0"], await db.Zeilen("""SELECT * FROM "__EFMigrationsHistory" """));
        Assert.Equal(3, (await Angewendet(db)).Length);
    }

    [Fact]
    public async Task Dubletten_brechen_verstaendlich_ab_und_aendern_nichts()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();
        await db.Ausleihen(TestDatenbank.AndererStudent);
        var (schema, daten) = (await Schema.Vollstaendig(db), await Schema.Daten(db));

        var fehler = await Assert.ThrowsAsync<PostgresException>(db.Migrieren);

        Assert.Contains("mehrere offene Ausleihen: TESTKEY1.", fehler.MessageText);
        Assert.DoesNotContain("100000", fehler.MessageText);
        Assert.Equal(schema, await Schema.Vollstaendig(db));
        Assert.Equal(daten, await Schema.Daten(db));
        Assert.DoesNotContain(await Angewendet(db), id => id.EndsWith("EineOffeneAusleiheJeEkey"));

        // Nach der Klärung durch einen Menschen läuft sie durch.
        await db.Sql("UPDATE ausleihe SET ende = now() WHERE ausleihnr = 2");
        await db.Migrieren();
        Assert.Contains(Schema.Index, await Schema.Vollstaendig(db));
    }

    [Fact]
    public async Task Leere_Datenbank_wird_abgelehnt_statt_angelegt()
    {
        var db = await server.LeereDatenbank();

        var fehler = await Assert.ThrowsAsync<PostgresException>(db.Migrieren);

        Assert.Contains("db.sql", fehler.MessageText);
        Assert.Empty(await Schema.Vollstaendig(db));
    }

    [Fact]
    public async Task Zweiter_Lauf_aendert_nichts()
    {
        var db = await server.Migriert.NeueDatenbank();
        var schema = await Schema.Vollstaendig(db);

        await db.Migrieren();

        Assert.Equal(schema, await Schema.Vollstaendig(db));
        Assert.Equal(3, (await Angewendet(db)).Length);
    }

    [Fact]
    public async Task Rueckweg_entfernt_nur_Neues_und_loescht_nie_den_Bestand()
    {
        var db = await MitVerlauf();
        var (schema, daten) = (await Schema.Vollstaendig(db), await Schema.Daten(db));
        await db.Migrieren();

        await MigrierenBis(db, Migration.InitialDatabase);

        Assert.Equal(schema, await Schema.Vollstaendig(db));
        Assert.Equal(daten, await Schema.Daten(db));
    }

    [Fact]
    public async Task Modell_entspricht_genau_dem_migrierten_Schema()
    {
        var ausModell = await server.LeereDatenbank();
        await using (var kontext = ausModell.Kontext())
        {
            await ausModell.Sql(kontext.Database.GenerateCreateScript());
            Assert.False(kontext.Database.HasPendingModelChanges());
        }

        Assert.Equal(await Schema.Ekey(await server.Migriert.NeueDatenbank()), await Schema.Ekey(ausModell));
    }

    private static async Task MigrierenBis(TestDatenbank db, string ziel)
    {
        await using var kontext = db.Kontext();
        await kontext.GetService<IMigrator>().MigrateAsync(ziel, Abbruch);
    }

    private static async Task<string[]> Angewendet(TestDatenbank db)
    {
        await using var kontext = db.Kontext();
        return [.. await kontext.Database.GetAppliedMigrationsAsync(Abbruch)];
    }

    /// <summary>Bestand mit beendeter, gesperrter und offener Ausleihe.</summary>
    private async Task<TestDatenbank> MitVerlauf()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();
        await db.Zurueckgeben();
        await db.Ausleihen(TestDatenbank.AndererStudent);
        await db.Sperren();
        await db.GesperrtenZuruecknehmen();
        await db.Entsperren();
        await db.Ausleihen();
        return db;
    }
}
