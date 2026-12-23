using System.Reflection;
using EKeyManager.Backend.Infrastructure;

var version = Assembly.GetExecutingAssembly()
    .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
    ?? "unbekannt";

// Konfiguration: appsettings.json, lokal User Secrets, auf dem Server Umgebungsvariablen
// (Abschnitte mit doppeltem Unterstrich getrennt). Geheimnisse nie in appsettings.json.
var builder = WebApplication.CreateBuilder(args);
builder.AddGrundgeruest();

var app = builder.Build();
app.UseGrundgeruest();

app.MapGet("/health", () => Results.Ok(new { status = "ok", version }));

app.Run();

/// <summary>Sichtbar für die WebApplicationFactory der Tests.</summary>
public partial class Program;
