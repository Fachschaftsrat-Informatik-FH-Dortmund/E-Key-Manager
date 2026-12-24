using System.Net.Http.Json;
using System.Text.Json;
using EKeyManager.Backend.Tests;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;

namespace EKeyManager.Datenbank.Tests;

/// <summary>Der echte Dienst auf der Datenbank eines Tests, mit Test-Tokens statt Authentik.</summary>
internal sealed class Testdienst(TestDatenbank db) : IAsyncDisposable
{
    private readonly WebApplicationFactory<Program> fabrik = new WebApplicationFactory<Program>().WithWebHostBuilder(
        host => host.UseSetting("ConnectionStrings:Ekey", db.Verbindungszeichenfolge)
            .ConfigureTestServices(Testanmeldung.Einrichten));

    private static CancellationToken Abbruch => TestContext.Current.CancellationToken;

    public HttpClient Ausgabe => fabrik.CreateClient().Als(Testanmeldung.Ausgabe);

    public HttpClient Admin => fabrik.CreateClient().Als(Testanmeldung.Admin);

    public Task<JsonElement> Lesen(string pfad) => Ausgabe.GetFromJsonAsync<JsonElement>(pfad, Abbruch);

    public Task<HttpResponseMessage> Senden(string pfad, object? inhalt = null) =>
        Ausgabe.PostAsJsonAsync(pfad, inhalt ?? new { }, Abbruch);

    public ValueTask DisposeAsync() => fabrik.DisposeAsync();
}
