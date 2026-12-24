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
    private const string Bestand = "ekey_vorlage", BestandMigriert = "ekey_vorlage_migriert";
    private static int zaehler;
    private readonly PostgreSqlContainer container;
    private readonly string vorlage;

    public PostgresServer()
        : this(new PostgreSqlBuilder("postgres:16").Build(), Bestand)
    {
    }

    private PostgresServer(PostgreSqlContainer container, string vorlage)
    {
        this.container = container;
        this.vorlage = vorlage;
    }

    /// <summary>Derselbe Server, aber neue Datenbanken haben bereits alle Migrationen.</summary>
    public PostgresServer Migriert => new(container, BestandMigriert);

    public async ValueTask InitializeAsync()
    {
        await container.StartAsync(TestContext.Current.CancellationToken);
        await Ausfuehren("postgres", $"CREATE DATABASE {Bestand}");
        await Ausfuehren(Bestand, await Datei("kasse.sql"));
        await Ausfuehren(Bestand, await Datei("db.sql"));
        // db.sql legt Beispieldaten an, die Tests beginnen leer und mit Ausleihe Nr. 1.
        await Ausfuehren(Bestand,
            """TRUNCATE ekey, student, ausleihe, "Einnahmen", "Ausgaben" RESTART IDENTITY""");

        await Ausfuehren("postgres", $"CREATE DATABASE {BestandMigriert} TEMPLATE {Bestand}");
        await new TestDatenbank(Verbindung(BestandMigriert)).Migrieren();
        await Ausfuehren(BestandMigriert, await Datei("datenbankrolle.sql"));
        await Ausfuehren(BestandMigriert, $"ALTER ROLE ekey_dienst PASSWORD '{TestDatenbank.Dienstpasswort}'");
    }

    public ValueTask DisposeAsync() => container.DisposeAsync();

    public async Task<TestDatenbank> NeueDatenbank()
    {
        var name = $"test_{Interlocked.Increment(ref zaehler)}";
        await Ausfuehren("postgres", $"CREATE DATABASE {name} TEMPLATE {vorlage}");
        return new TestDatenbank(Verbindung(name));
    }

    /// <summary>Eine Datenbank ganz ohne Tabellen.</summary>
    public async Task<TestDatenbank> LeereDatenbank()
    {
        var name = $"leer_{Interlocked.Increment(ref zaehler)}";
        await Ausfuehren("postgres", $"CREATE DATABASE {name}");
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
