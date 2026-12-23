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
