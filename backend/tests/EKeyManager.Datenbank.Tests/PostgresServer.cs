using EKeyManager.Datenbank.Tests;
using Npgsql;
using Testcontainers.PostgreSql;

[assembly: AssemblyFixture(typeof(PostgresServer))]

namespace EKeyManager.Datenbank.Tests;

/// <summary>
/// Ein PostgreSQL-Container für alle Tests. Aus <c>db.sql</c> entsteht einmal eine Vorlage,
/// jeder Test bekommt davon eine eigene Kopie. So stören sich Tests nicht und laufen parallel.
/// </summary>
public sealed class PostgresServer : IAsyncLifetime
{
    private const string Vorlage = "ekey_vorlage";
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:16").Build();
    private int zaehler;

    public async ValueTask InitializeAsync()
    {
        await container.StartAsync(TestContext.Current.CancellationToken);
        await Ausfuehren("postgres", $"CREATE DATABASE {Vorlage}");
        await Ausfuehren(Vorlage, await Datei("kasse.sql"));
        await Ausfuehren(Vorlage, await Datei("db.sql"));
        // db.sql legt Beispieldaten an, die Tests beginnen leer und mit Ausleihe Nr. 1.
        await Ausfuehren(Vorlage,
            """TRUNCATE ekey, student, ausleihe, "Einnahmen", "Ausgaben" RESTART IDENTITY""");
    }

    public ValueTask DisposeAsync() => container.DisposeAsync();

    public async Task<TestDatenbank> NeueDatenbank()
    {
        var name = $"test_{Interlocked.Increment(ref zaehler)}";
        await Ausfuehren("postgres", $"CREATE DATABASE {name} TEMPLATE {Vorlage}");
        return new TestDatenbank(Verbindung(name));
    }

    public static Task<string> Datei(string name) =>
        File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Sql", name), TestContext.Current.CancellationToken);

    // Ohne Pool, denn eine offene Verbindung zur Vorlage verhindert das Kopieren.
    private string Verbindung(string datenbank) =>
        new NpgsqlConnectionStringBuilder(container.GetConnectionString()) { Database = datenbank, Pooling = false }
            .ConnectionString;

    private async Task Ausfuehren(string datenbank, string sql)
    {
        await using var verbindung = new NpgsqlConnection(Verbindung(datenbank));
        await verbindung.OpenAsync(TestContext.Current.CancellationToken);
        await using var befehl = new NpgsqlCommand(sql, verbindung);
        await befehl.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);
    }
}
