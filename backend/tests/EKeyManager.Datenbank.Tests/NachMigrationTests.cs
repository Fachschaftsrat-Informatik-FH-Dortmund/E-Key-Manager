using Npgsql;

namespace EKeyManager.Datenbank.Tests;

/// <summary>Alle Pfandtests noch einmal, unverändert, gegen die migrierte Datenbank.</summary>
public class PfandbuchungNachMigrationTests(PostgresServer server) : PfandbuchungTests(server.Migriert);

/// <summary>
/// Das alte Node-Backend läuft bis zur Umstellung auf dem migrierten Schema weiter. Die
/// Befehle stammen wörtlich aus <c>restapi/src/ausleihe/queries.js</c>.
/// </summary>
public class NodeBackendNachMigrationTests(PostgresServer server)
{
    private const string Anlegen =
        "INSERT INTO ausleihe( matrnr, ekeyid, beginn, ende, notiz, letzte_rückmeldung, hat_studienbescheinigung, pfand) VALUES($1, $2, $3, $4, $5, $6, $7,25)";

    private const string Aendern =
        "UPDATE ausleihe SET ende=$2, notiz=$3, letzte_rückmeldung=$4, hat_studienbescheinigung=$5 WHERE ausleihnr=$1";

    [Fact]
    public async Task Ausleihe_anlegen_bearbeiten_und_beenden_geht_weiter()
    {
        var db = await (await server.Migriert.NeueDatenbank()).MitKey();

        // Etwas in der Vergangenheit, weil die Uhr des Containers leicht abweichen kann.
        await Ausfuehren(db, Anlegen, TestDatenbank.Student, TestDatenbank.Key, DateTime.UtcNow.AddMinutes(-5), null, "neu", null, true);
        await Ausfuehren(db, Aendern, 1, null, "geändert", new DateOnly(2026, 12, 1), true);
        await db.Zurueckgeben();

        Assert.Equal(["A-Ekey-1|15|25|1000001"], await db.Ausgaben());
        Assert.Empty(await db.Konsistenzpruefung());
    }

    [Fact]
    public async Task Zweite_Ausleihe_wird_abgelehnt_und_bucht_nichts()
    {
        var db = await (await server.Migriert.NeueDatenbank()).MitKey();
        await db.Ausleihen();

        await TestDatenbank.AbgelehntMit("23505", () => Ausfuehren(
            db, Anlegen, TestDatenbank.AndererStudent, TestDatenbank.Key, DateTime.UtcNow, null, null, null, null));

        Assert.Single(await db.Einnahmen());
        Assert.Equal(1, await db.OffeneAusleihen());
        await db.Zurueckgeben();
        Assert.Empty(await db.Konsistenzpruefung());
    }

    private static async Task Ausfuehren(TestDatenbank db, string sql, params object?[] werte)
    {
        await using var verbindung = await db.Oeffnen();
        await using var befehl = new NpgsqlCommand(sql, verbindung);
        foreach (var wert in werte)
        {
            befehl.Parameters.Add(new NpgsqlParameter { Value = wert ?? DBNull.Value });
        }

        await befehl.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
