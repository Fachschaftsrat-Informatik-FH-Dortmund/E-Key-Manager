using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EKeyManager.Backend.Infrastructure;

/// <summary>Einheitliche Fehlerantworten als Problem Details (RFC 9457) mit <c>code</c>.</summary>
public static class Fehlerformat
{
    public static void Vervollstaendigen(ProblemDetails problem) =>
        problem.Extensions.TryAdd("code", StandardCode(problem.Status));

    /// <summary>Kennung, unter der eine Fehlerantwort im Protokoll wiederzufinden ist.</summary>
    public static string TraceId(HttpContext http) => Activity.Current?.Id ?? http.TraceIdentifier;

    /// <summary>
    /// Protokolliert nur Typen und Aufrufliste. Die Ausnahme selbst nie an den Logger geben,
    /// sonst steht ihr Text im Protokoll.
    /// </summary>
    public static void Protokollieren(ILogger logger, HttpContext http, Exception exception)
    {
        var typen = new List<string>();
        for (var aktuell = exception; aktuell is not null; aktuell = aktuell.InnerException)
        {
            typen.Add(aktuell.GetType().FullName ?? aktuell.GetType().Name);
        }

        logger.LogError(
            "Unerwarteter Fehler {Ausnahmetypen}, TraceId {TraceId}{NeueZeile}{Aufrufliste}",
            string.Join(" <- ", typen), TraceId(http), Environment.NewLine, exception.StackTrace);
    }

    private static string StandardCode(int? status) => status switch
    {
        400 => "bad_request",
        401 => "unauthenticated",
        403 => "forbidden",
        404 => "not_found",
        405 => "method_not_allowed",
        409 => "conflict",
        413 => "payload_too_large",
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
        var ursache = exception is DbUpdateException { InnerException: { } innere } ? innere : exception;
        var problem = ursache switch
        {
            ApiException api => new ProblemDetails
            {
                Status = api.Status,
                Title = api.Message,
                Extensions = { ["code"] = api.Code },
            },
            BadHttpRequestException ungueltig => new ProblemDetails { Status = ungueltig.StatusCode },
            // Ein Nullzeichen in der Eingabe, das PostgreSQL in Texten nicht speichern kann.
            PostgresException { SqlState: PostgresErrorCodes.CharacterNotInRepertoire } =>
                new ProblemDetails { Status = StatusCodes.Status400BadRequest },
            // Zwei Anfragen haben dasselbe angelegt. Doppelte Buchungen der Kasse sind dagegen ein Datenfehler.
            PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, TableName: "ekey" or "student" or "ausleihe" } =>
                new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Jemand anderes war gleichzeitig schneller. Bitte neu laden.",
                },
            _ => new ProblemDetails { Status = StatusCodes.Status500InternalServerError },
        };

        if (problem.Status >= StatusCodes.Status500InternalServerError)
        {
            Fehlerformat.Protokollieren(logger, http, exception);
        }

        http.Response.StatusCode = problem.Status!.Value;
        await problemDetails.WriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = problem });
        return true;
    }
}

/// <summary>
/// Springt ein, wenn der Aufrufer laut Accept-Header kein JSON erwartet, etwa beim Abruf
/// eines PDF. ASP.NET Core schriebe dann gar keine Problem Details.
/// </summary>
public sealed class ProblemDetailsTrotzAcceptHeader : IProblemDetailsWriter
{
    private const string Json = "application/problem+json";

    public bool CanWrite(ProblemDetailsContext context) => context.HttpContext.Request.Headers.Accept != Json;

    public ValueTask WriteAsync(ProblemDetailsContext context)
    {
        // Mit passendem Header übernimmt der Standard-Writer, so bleibt das Format überall gleich.
        context.HttpContext.Request.Headers.Accept = Json;
        return context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(context);
    }
}
