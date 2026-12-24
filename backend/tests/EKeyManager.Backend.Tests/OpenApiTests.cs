using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi;

namespace EKeyManager.Backend.Tests;

/// <summary>
/// <c>backend/openapi.json</c> ist der Vertrag mit der Oberfläche. Nach gewollten Änderungen
/// schreibt <c>OPENAPI_SCHREIBEN=1 dotnet test --project tests/EKeyManager.Backend.Tests</c> ihn neu.
/// </summary>
public class OpenApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static CancellationToken Abbruch => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Vertrag_ist_aktuell()
    {
        var dokument = await factory.Services.GetRequiredKeyedService<IOpenApiDocumentProvider>("v1")
            .GetOpenApiDocumentAsync(Abbruch);
        var aktuell = (await dokument.SerializeAsJsonAsync(OpenApiSpecVersion.OpenApi3_1, Abbruch)).ReplaceLineEndings("\n") + "\n";
        if (Environment.GetEnvironmentVariable("OPENAPI_SCHREIBEN") == "1")
        {
            await File.WriteAllTextAsync(Datei(), aktuell, Abbruch);
        }

        Assert.Equal((await File.ReadAllTextAsync(Datei(), Abbruch)).ReplaceLineEndings("\n"), aktuell);
    }

    private static string Datei([CallerFilePath] string quelle = "") =>
        Path.Combine(Path.GetDirectoryName(quelle)!, "..", "..", "openapi.json");
}
