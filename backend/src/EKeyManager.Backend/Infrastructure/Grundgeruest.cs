namespace EKeyManager.Backend.Infrastructure;

/// <summary>Fehlerformat und Protokollierung. Getrennt von Program, damit Tests eigene Routen ergänzen können.</summary>
public static class Grundgeruest
{
    public static void AddGrundgeruest(this WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
        builder.Services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context => Fehlerformat.Vervollstaendigen(context.ProblemDetails));
        builder.Services.AddSingleton<IProblemDetailsWriter, ProblemDetailsTrotzAcceptHeader>();
        builder.Services.AddExceptionHandler<FehlerHandler>();

        // Im Code statt in appsettings.json: Die Datei fehlt, wenn der Dienst aus einem anderen
        // Ordner startet. ASP.NET Core protokolliert dann jede Anfrage mit Pfad und Query.
        builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore", LogLevel.Warning);

        // Schreibt sonst bei Fehlern nach Beginn der Antwort den Ausnahmetext ins Protokoll.
        // Diese Fälle protokolliert AnfrageProtokoll ohne Text.
        builder.Logging.AddFilter("Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware", LogLevel.None);
    }

    public static void UseGrundgeruest(this WebApplication app)
    {
        app.UseMiddleware<AnfrageProtokoll>();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
    }
}
