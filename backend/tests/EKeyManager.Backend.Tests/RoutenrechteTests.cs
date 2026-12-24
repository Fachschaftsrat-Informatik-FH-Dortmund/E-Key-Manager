using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace EKeyManager.Backend.Tests;

/// <summary>
/// Prüft jede Route des Dienstes, auch künftige. Wer eine Route ohne Anmeldung oder nur für
/// Admins ergänzt, muss sie hier eintragen.
/// </summary>
public class RoutenrechteTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly string[] OhneAnmeldung = ["GET /health", "GET /health/datenbank"];

    private static readonly string[] NurAdmin =
    [
        "POST /api/ekeys", "PUT /api/ekeys/{ekeyId}", "DELETE /api/ekeys/{ekeyId}",
        "POST /api/ekeys/{ekeyId}/entsperren", "POST /api/ekeys/{ekeyId}/zuruecknehmen",
    ];

    [Fact]
    public async Task Jede_Route_verlangt_die_vorgesehene_Rolle()
    {
        await using var dienst = factory.WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Ekey", "")
            .ConfigureTestServices(Testanmeldung.Einrichten));
        var client = dienst.CreateClient();
        var routen = dienst.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .SelectMany(endpunkt => endpunkt.Metadata.GetRequiredMetadata<HttpMethodMetadata>().HttpMethods
                .Select(methode => $"{methode} /{endpunkt.RoutePattern.RawText!.Trim('/')}"))
            .ToList();

        Assert.Contains("GET /api/ich", routen);
        Assert.Empty(OhneAnmeldung.Concat(NurAdmin).Except(routen));
        foreach (var route in routen)
        {
            var offen = OhneAnmeldung.Contains(route);
            var ohneToken = await Abgelehnt(client, route, null);
            var ohneGruppe = await Abgelehnt(client, route, Testanmeldung.Token(["studierende"]));
            var ausgabe = await Abgelehnt(client, route, Testanmeldung.Token([Testanmeldung.Ausgabe]));
            var admin = await Abgelehnt(client, route, Testanmeldung.Token([Testanmeldung.Admin]));

            Assert.Equal(
                (route,
                    offen ? null : HttpStatusCode.Unauthorized,
                    offen ? null : HttpStatusCode.Forbidden,
                    NurAdmin.Contains(route) ? HttpStatusCode.Forbidden : (HttpStatusCode?)null,
                    (HttpStatusCode?)null),
                (route, ohneToken, ohneGruppe, ausgabe, admin));
        }
    }

    /// <summary>401 oder 403. Andere Antworten, auch fachliche Fehler, heißen: Die Rolle genügt.</summary>
    private static async Task<HttpStatusCode?> Abgelehnt(HttpClient client, string route, string? token)
    {
        var teile = route.Split(' ');
        using var anfrage = new HttpRequestMessage(new HttpMethod(teile[0]), Regex.Replace(teile[1], "{[^}]*}", "1"));
        anfrage.Headers.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);
        var status = (await client.SendAsync(anfrage, TestContext.Current.CancellationToken)).StatusCode;
        return status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden ? status : null;
    }
}
