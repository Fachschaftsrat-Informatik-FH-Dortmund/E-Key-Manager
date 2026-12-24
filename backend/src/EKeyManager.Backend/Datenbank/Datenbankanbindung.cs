using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EKeyManager.Backend.Datenbank;

public static class Datenbankanbindung
{
    /// <summary>Umgebungsvariable <c>ConnectionStrings__Ekey</c>, lokal User Secret <c>ConnectionStrings:Ekey</c>.</summary>
    private const string Name = "Ekey";

    public static void AddDatenbank(this WebApplicationBuilder builder) =>
        builder.Services.AddDbContext<EkeyDbContext>((dienste, optionen) => optionen.UseNpgsql(
            dienste.GetRequiredService<IConfiguration>().GetConnectionString(Name),
            npgsql => npgsql.MigrationsHistoryTable(EkeyDbContext.Migrationstabelle)));

    /// <summary>
    /// Getrennt von <c>/health</c>: Ein Neustart des Dienstes behebt keine ausgefallene Datenbank.
    /// </summary>
    public static void MapDatenbankHealth(this WebApplication app) =>
        app.MapGet("/health/datenbank", async (
            EkeyDbContext db, IConfiguration konfiguration, CancellationToken abbruch) =>
        {
            if (string.IsNullOrWhiteSpace(konfiguration.GetConnectionString(Name)))
            {
                return NichtBereit("datenbank_nicht_konfiguriert", "Die Datenbank ist nicht konfiguriert.");
            }

            using var frist = CancellationTokenSource.CreateLinkedTokenSource(abbruch);
            frist.CancelAfter(TimeSpan.FromSeconds(3));
            try
            {
                if (await db.Database.CanConnectAsync(frist.Token))
                {
                    return Results.Ok(new { status = "ok" });
                }
            }
            catch (OperationCanceledException) when (!abbruch.IsCancellationRequested)
            {
                // Frist abgelaufen, gilt als nicht erreichbar.
            }

            return NichtBereit("datenbank_nicht_erreichbar", "Die Datenbank ist nicht erreichbar.");
        }).AllowAnonymous().ExcludeFromDescription();

    /// <summary>
    /// Wendet ausstehende Migrationen an. Läuft nur über den Befehl <c>migrieren</c>, nie beim
    /// Start des Dienstes. Liefert den Exit-Code.
    /// </summary>
    public static async Task<int> Migrieren(this WebApplication app)
    {
        if (string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString(Name)))
        {
            await Console.Error.WriteLineAsync("ConnectionStrings__Ekey ist nicht gesetzt.");
            return 1;
        }

        await using var bereich = app.Services.CreateAsyncScope();
        var db = bereich.ServiceProvider.GetRequiredService<EkeyDbContext>();
        try
        {
            var ausstehend = (await db.Database.GetPendingMigrationsAsync()).ToList();
            await db.Database.MigrateAsync();
            Console.WriteLine(ausstehend.Count == 0
                ? "Die Datenbank ist bereits aktuell."
                : $"Angewendet: {string.Join(", ", ausstehend)}");
            return 0;
        }
        catch (PostgresException fehler)
        {
            // Nur den Haupttext ausgeben, die Einzelheiten von PostgreSQL können Zeileninhalte nennen.
            await Console.Error.WriteLineAsync($"Migration abgebrochen: {fehler.MessageText} ({fehler.SqlState})");
            return 1;
        }
        catch (NpgsqlException fehler)
        {
            await Console.Error.WriteLineAsync($"Keine Verbindung zur Datenbank: {fehler.Message}");
            return 1;
        }
    }

    private static IResult NichtBereit(string code, string titel) => Results.Problem(
        title: titel,
        statusCode: StatusCodes.Status503ServiceUnavailable,
        extensions: new Dictionary<string, object?> { ["code"] = code });
}
