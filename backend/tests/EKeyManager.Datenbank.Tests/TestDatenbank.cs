using EKeyManager.Backend.Datenbank;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EKeyManager.Datenbank.Tests;

/// <summary>Datenbank eines Tests, mit den SQL-Aufrufen, die das heutige Backend absetzt.</summary>
public sealed class TestDatenbank(string verbindungszeichenfolge)
{
    /// <summary>Erfundene Matrikelnummern.</summary>
    public const int Student = 1000001, AndererStudent = 1000002;

    public const string Key = "TESTKEY1", Dienstpasswort = "erfunden";

    private static CancellationToken Abbruch => TestContext.Current.CancellationToken;

    public string Verbindungszeichenfolge => verbindungszeichenfolge;

    /// <summary>Mit der eingeschränkten Rolle des Dienstes, nur in migrierten Datenbanken.</summary>
    public string Dienstverbindung => new NpgsqlConnectionStringBuilder(verbindungszeichenfolge)
    { Username = "ekey_dienst", Password = Dienstpasswort }.ConnectionString;

    public EkeyDbContext Kontext() => new(new DbContextOptionsBuilder<EkeyDbContext>()
        .UseNpgsql(verbindungszeichenfolge, npgsql => npgsql.MigrationsHistoryTable(EkeyDbContext.Migrationstabelle))
        .Options);

    public async Task Migrieren()
    {
        await using var kontext = Kontext();
        await kontext.Database.MigrateAsync(Abbruch);
    }

    public async Task<NpgsqlConnection> Oeffnen()
    {
        var verbindung = new NpgsqlConnection(verbindungszeichenfolge);
        await verbindung.OpenAsync(Abbruch);
        return verbindung;
    }

    /// <summary>Legt zwei Studierende und einen E-Key an.</summary>
    public async Task<TestDatenbank> MitKey(string besitzer = "FSR", string zustand = "funktioniert")
    {
        await Sql($"""
            INSERT INTO student VALUES ({Student}, 'Erika', 'Beispiel', 'erika@example.org'),
                                       ({AndererStudent}, 'Max', 'Beispiel', 'max@example.org');
            INSERT INTO ekey VALUES ('{Key}', '{besitzer}', '{zustand}', 'STUD', NULL)
            """);
        return this;
    }

    public async Task Sql(string sql)
    {
        await using var verbindung = await Oeffnen();
        await Sql(verbindung, sql);
    }

    public static async Task Sql(NpgsqlConnection verbindung, string sql)
    {
        await using var befehl = new NpgsqlCommand(sql, verbindung);
        await befehl.ExecuteNonQueryAsync(Abbruch);
    }

    /// <summary>Ergebniszeilen, Spalten mit <c>|</c> getrennt.</summary>
    public async Task<string[]> Zeilen(string sql)
    {
        await using var verbindung = await Oeffnen();
        await using var befehl = new NpgsqlCommand(sql, verbindung);
        await using var leser = await befehl.ExecuteReaderAsync(Abbruch);
        var zeilen = new List<string>();
        while (await leser.ReadAsync(Abbruch))
        {
            zeilen.Add(string.Join('|', Enumerable.Range(0, leser.FieldCount)
                .Select(i => leser.IsDBNull(i) ? "NULL" : leser.GetValue(i).ToString())));
        }

        return [.. zeilen];
    }

    public static string AusleiheSql(int student = Student, string beginn = "now()") =>
        $"INSERT INTO ausleihe (matrnr, ekeyid, beginn, pfand) VALUES ({student}, '{Key}', {beginn}, 25)";

    public Task Ausleihen(int student = Student) => Sql(AusleiheSql(student));

    public Task Zurueckgeben(string key = Key) => Sql($"SELECT keyzurueckgeben('{key}')");

    public Task Sperren(string key = Key) => Sql($"SELECT keysperren('{key}')");

    public Task GesperrtenZuruecknehmen(string key = Key) => Sql($"SELECT keyzurueck('{key}')");

    public Task Entsperren(string key = Key) => Sql($"SELECT keyentsperren('{key}', 'geprüft')");

    public async Task<string> KeyStand() =>
        Assert.Single(await Zeilen($"SELECT besitzer, zustand FROM ekey WHERE ekeyid = '{Key}'"));

    public Task<string[]> Einnahmen() =>
        Zeilen("""SELECT "Id", "EinnahmeKategorie", "Betrag", "EinzahlName" FROM "Einnahmen" ORDER BY "Id" """);

    public Task<string[]> Ausgaben() =>
        Zeilen("""SELECT "Id", "AusgabenKategorie", "Betrag", "EmpfängerName" FROM "Ausgaben" ORDER BY "Id" """);

    public Task<string[]> Vorgaenge() =>
        Zeilen("SELECT art, ekeyid, ausleihnr, benutzer_id, benutzer_name FROM vorgang ORDER BY vorgangnr");

    public async Task<int> OffeneAusleihen() =>
        (await Zeilen("SELECT 1 FROM ausleihe WHERE ende IS NULL")).Length;

    public async Task<string[]> Konsistenzpruefung() =>
        await Zeilen(await PostgresServer.Datei("konsistenzpruefung.sql"));

    public static async Task AbgelehntMit(string sqlState, Func<Task> vorgang) =>
        Assert.Equal(sqlState, (await Assert.ThrowsAsync<PostgresException>(vorgang)).SqlState);
}
