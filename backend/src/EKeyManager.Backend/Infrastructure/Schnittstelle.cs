using System.Text.Json.Serialization;

namespace EKeyManager.Backend.Infrastructure;

/// <summary>JSON-Format und OpenAPI-Beschreibung der API.</summary>
public static class Schnittstelle
{
    public static void AddSchnittstelle(this WebApplicationBuilder builder)
    {
        builder.Services.ConfigureHttpJsonOptions(optionen =>
        {
            var json = optionen.SerializerOptions;
            json.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
            json.NumberHandling = JsonNumberHandling.Strict;
            // Fehlende oder leere Pflichtangaben sind damit 400 statt null im Code.
            json.RespectNullableAnnotations = true;
            json.RespectRequiredConstructorParameters = true;
        });

        builder.Services.AddValidation();

        // Nur für backend/openapi.json, der Dienst selbst liefert die Beschreibung nicht aus.
        builder.Services.AddOpenApi(optionen => optionen.AddDocumentTransformer((dokument, _, _) =>
        {
            dokument.Info = new()
            {
                Title = "E-Key-Manager",
                Version = "1",
                Description = "Jede Route verlangt ein Access-Token von Authentik. Fehler kommen immer als Problem Details "
                    + "mit dem zusätzlichen Feld code, auch 401 und 403.",
            };
            dokument.Servers = null;
            return Task.CompletedTask;
        }));
    }
}
