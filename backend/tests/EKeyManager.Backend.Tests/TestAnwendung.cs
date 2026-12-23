using System.Collections.Concurrent;
using EKeyManager.Backend.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Logging;

namespace EKeyManager.Backend.Tests;

/// <summary>Das echte Grundgerüst mit zusätzlichen Routen, die absichtlich scheitern.</summary>
internal sealed class TestAnwendung : IAsyncDisposable
{
    /// <summary>Erfundener Wert, der in keiner Antwort und keinem Protokoll auftauchen darf.</summary>
    public const string Geheim = "GEHEIM-0000000";

    private readonly WebApplication app;
    private readonly ProtokollSammler sammler = new();

    private TestAnwendung(string umgebung)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = umgebung });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders().SetMinimumLevel(LogLevel.Information).AddProvider(sammler);
        builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.Warning);
        builder.AddGrundgeruest();

        app = builder.Build();
        app.UseGrundgeruest();
        app.MapGet("/fachfehler", void () => throw new ApiException(409, "ekey_verliehen", "Der E-Key ist verliehen."));
        app.MapGet("/absturz/{wert}", void (string wert) =>
            throw new InvalidOperationException(wert, new FormatException(wert)));
        app.MapGet("/zahl", (int wert) => wert);
        app.MapPost("/json", (Eingabe eingabe) => eingabe);
        app.MapGet("/zu-gross", void () =>
            throw new BadHttpRequestException(Geheim, StatusCodes.Status413PayloadTooLarge));
        app.MapGet("/mitten-in-der-antwort", async (HttpContext http) =>
        {
            await http.Response.WriteAsync("Anfang");
            await http.Response.Body.FlushAsync();
            throw new InvalidOperationException(Geheim);
        });
        app.MapGet("/langsam", async (CancellationToken abbruch) =>
        {
            LangsamBegonnen.TrySetResult();
            await Task.Delay(Timeout.Infinite, abbruch);
        });
        app.MapGet("/zeitlimit", void () => throw new OperationCanceledException(Geheim));
        app.MapGet("/ok/{wert}", (string wert) => Results.Ok());
    }

    public TaskCompletionSource LangsamBegonnen { get; } = new();

    public HttpClient Client { get; private set; } = null!;

    public string Protokoll => string.Join('\n', sammler.Zeilen);

    public static async Task<TestAnwendung> Starten(string umgebung = "Production")
    {
        var anwendung = new TestAnwendung(umgebung);
        await anwendung.app.StartAsync(TestContext.Current.CancellationToken);
        anwendung.Client = anwendung.app.GetTestClient();
        return anwendung;
    }

    /// <summary>Wartet auf eine Protokollzeile, die erst nach dem Ende der Anfrage entsteht.</summary>
    public async Task WartenAuf(string text)
    {
        for (var versuch = 0; versuch < 200 && !Protokoll.Contains(text); versuch++)
        {
            await Task.Delay(25, TestContext.Current.CancellationToken);
        }

        Assert.Contains(text, Protokoll);
    }

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();
        await app.DisposeAsync();
    }

    internal sealed record Eingabe(int Zahl);

    private sealed class ProtokollSammler : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Zeilen { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        // Die Ausnahme gehört dazu, denn echte Protokollausgaben schreiben sie ebenfalls.
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Zeilen.Enqueue($"{logLevel}: {formatter(state, exception)} {exception}");

        public void Dispose()
        {
        }
    }
}
