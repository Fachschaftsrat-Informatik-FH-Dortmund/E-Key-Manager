using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;

namespace EKeyManager.Backend.Tests;

public class VertragTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static CancellationToken Abbruch => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("Anna Lena", "von der Heide-Müller")]
    [InlineData("Zoë", "O'Neill \"Nel\" & Söhne")]
    [InlineData("Đặng", "Şahin Łukasz")]
    [InlineData("<script>alert(1)</script>", "{nachname} {{x}}")]
    public async Task Beide_Kopien_nennen_die_vollstaendigen_Angaben(string vorname, string nachname)
    {
        var antwort = await Drucken(vorname, nachname);

        Assert.Equal(HttpStatusCode.OK, antwort.StatusCode);
        Assert.Equal("text/html", antwort.Content.Headers.ContentType?.MediaType);
        var html = await antwort.Content.ReadAsStringAsync(Abbruch);
        Assert.DoesNotContain("<script", html);
        var kopien = Regex.Matches(html, "<section.*?</section>", RegexOptions.Singleline);
        Assert.Equal(2, kopien.Count);
        Assert.Contains("Exemplar für den Fachschaftsrat", kopien[0].Value);
        Assert.Contains("Exemplar für die ausleihende Person", kopien[1].Value);
        foreach (Match kopie in kopien)
        {
            var felder = Regex.Matches(kopie.Value, "<dd>(.*?)</dd>").Select(feld => WebUtility.HtmlDecode(feld.Groups[1].Value));
            Assert.Equal([vorname, nachname, "1000003", "test.person000@stud.fh-dortmund.de", "24CHR0001"], felder);
        }
    }

    [Theory]
    [InlineData(" ", "Beispiel")]
    [InlineData("Erika", "")]
    public async Task Ohne_Namen_gibt_es_keinen_Vertrag(string vorname, string nachname) =>
        await Problem.Pruefen(await Drucken(vorname, nachname), HttpStatusCode.BadRequest, "bad_request");

    private Task<HttpResponseMessage> Drucken(string vorname, string nachname)
    {
        var auftrag = new JsonObject
        {
            ["ekeyId"] = "24CHR0001",
            ["student"] = new JsonObject
            {
                ["matrikelnummer"] = 1000003,
                ["vorname"] = vorname,
                ["nachname"] = nachname,
                ["email"] = "test.person000@stud.fh-dortmund.de",
            },
        };
        return factory.WithWebHostBuilder(host => host.ConfigureTestServices(Testanmeldung.Einrichten)).CreateClient()
            .Als(Testanmeldung.Ausgabe)
            .PostAsync("/api/vertrag", new StringContent(auftrag.ToJsonString(), Encoding.UTF8, "application/json"), Abbruch);
    }
}
