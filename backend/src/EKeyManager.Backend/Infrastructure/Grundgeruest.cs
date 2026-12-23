namespace EKeyManager.Backend.Infrastructure;

/// <summary>Fehlerformat und Protokollierung. Getrennt von Program, damit Tests eigene Routen ergänzen können.</summary>
public static class Grundgeruest
{
    public static void AddGrundgeruest(this WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
        builder.Services.AddProblemDetails(options =>
            options.CustomizeProblemDetails = context => Fehlerformat.Vervollstaendigen(context.ProblemDetails));
        builder.Services.AddExceptionHandler<FehlerHandler>();
    }

    public static void UseGrundgeruest(this WebApplication app)
    {
        app.UseMiddleware<AnfrageProtokoll>();
        app.UseExceptionHandler();
        app.UseStatusCodePages();
    }
}
