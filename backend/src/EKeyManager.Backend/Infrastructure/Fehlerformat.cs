using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EKeyManager.Backend.Infrastructure;

/// <summary>Einheitliche Fehlerantworten als Problem Details (RFC 9457) mit <c>code</c>.</summary>
public static class Fehlerformat
{
    public static void Vervollstaendigen(ProblemDetails problem) =>
        problem.Extensions.TryAdd("code", StandardCode(problem.Status));

    /// <summary>Kennung, unter der eine Fehlerantwort im Protokoll wiederzufinden ist.</summary>
    public static string TraceId(HttpContext http) => Activity.Current?.Id ?? http.TraceIdentifier;

    private static string StandardCode(int? status) => status switch
    {
        400 => "bad_request",
        401 => "unauthenticated",
        403 => "forbidden",
        404 => "not_found",
        405 => "method_not_allowed",
        409 => "conflict",
        415 => "unsupported_media_type",
        429 => "rate_limited",
        >= 500 => "internal_error",
        _ => "error",
    };
}

/// <summary>
/// Übersetzt jede Ausnahme in Problem Details. Behandelte Ausnahmen protokolliert
/// ASP.NET Core ab .NET 10 nicht mehr selbst. Das ist hier gewollt, weil
/// Ausnahmetexte Personendaten enthalten können, etwa aus Datenbankfehlern.
/// </summary>
public sealed class FehlerHandler(IProblemDetailsService problemDetails, ILogger<FehlerHandler> logger)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext http, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            ApiException api => new ProblemDetails
            {
                Status = api.Status,
                Title = api.Message,
                Extensions = { ["code"] = api.Code },
            },
            BadHttpRequestException ungueltig => new ProblemDetails { Status = ungueltig.StatusCode },
            _ => new ProblemDetails { Status = StatusCodes.Status500InternalServerError },
        };

        if (problem.Status >= StatusCodes.Status500InternalServerError)
        {
            // Nur Typen und Aufrufliste. Die Ausnahme selbst nie übergeben, sonst steht ihr Text im Log.
            logger.LogError(
                "Unerwarteter Fehler {Ausnahmetypen}, TraceId {TraceId}{NeueZeile}{Aufrufliste}",
                Typen(exception), Fehlerformat.TraceId(http), Environment.NewLine, exception.StackTrace);
        }

        http.Response.StatusCode = problem.Status!.Value;
        await problemDetails.WriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = problem });
        return true;
    }

    private static string Typen(Exception exception)
    {
        var typen = new List<string>();
        for (var aktuell = exception; aktuell is not null; aktuell = aktuell.InnerException)
        {
            typen.Add(aktuell.GetType().FullName ?? aktuell.GetType().Name);
        }

        return string.Join(" <- ", typen);
    }
}
