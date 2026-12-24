using System.Reflection;
using EKeyManager.Backend.Anmeldung;
using EKeyManager.Backend.Ausleihen;
using EKeyManager.Backend.Datenbank;
using EKeyManager.Backend.Ekeys;
using EKeyManager.Backend.Infrastructure;
using EKeyManager.Backend.Vertrag;

var version = Assembly.GetExecutingAssembly()
    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
    ?? "unbekannt";

// Konfiguration: appsettings.json, lokal User Secrets, auf dem Server Umgebungsvariablen
// (Abschnitte mit doppeltem Unterstrich getrennt). Geheimnisse nie in appsettings.json.
var builder = WebApplication.CreateBuilder(args);
builder.AddGrundgeruest();
builder.AddDatenbank();
builder.AddAnmeldung();
builder.AddSchnittstelle();

var migrieren = args is ["migrieren"];
if (migrieren)
{
    // Der Befehl meldet sein Ergebnis selbst. EF gäbe zusätzlich jedes SQL aus, auch erwartete Fehler.
    builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.None);
}

var app = builder.Build();

if (migrieren)
{
    return await app.Migrieren();
}

app.UseGrundgeruest();
app.UseAnmeldung();

app.MapGet("/health", () => Results.Ok(new { status = "ok", version })).AllowAnonymous().ExcludeFromDescription();
app.MapDatenbankHealth();

var api = app.MapGroup("/api").WithTags("E-Key-Manager");
api.MapIch();
api.MapEkeysLesen();
api.MapEkeysVerwalten();
api.MapEkeysSperren();
api.MapAusleihenLesen();
api.MapAusleihenBuchen();
api.MapVertragDrucken();

app.Run();
return 0;

/// <summary>Sichtbar für die WebApplicationFactory der Tests.</summary>
public partial class Program;
