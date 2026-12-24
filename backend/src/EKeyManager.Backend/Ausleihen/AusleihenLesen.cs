using System.ComponentModel;
using EKeyManager.Backend.Datenbank;
using EKeyManager.Backend.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EKeyManager.Backend.Ausleihen;

public static class AusleihenLesen
{
    public static void MapAusleihenLesen(this IEndpointRouteBuilder api)
    {
        api.MapGet("/ausleihen", Alle)
            .WithSummary("Offene Ausleihen, neueste zuerst. Mit alle=true auch beendete.");
        api.MapPost("/ausleihen/suche", Suchen)
            .WithSummary("Ausleihen nach Matrikelnummer oder Mailadressen. Per POST, damit beides nicht in Logs steht.")
            .ProducesProblem(StatusCodes.Status400BadRequest);
    }

    private static Task<List<AusleiheAntwort>> Alle(EkeyDbContext db, CancellationToken abbruch, bool alle = false) =>
        Laden(db.Ausleihen, alle, abbruch);

    private static Task<List<AusleiheAntwort>> Suchen(Suche suche, EkeyDbContext db, CancellationToken abbruch)
    {
        var emails = (suche.Emails ?? []).Where(e => !string.IsNullOrWhiteSpace(e))
            .Select(e => e!.Trim().ToLowerInvariant()).ToList();
        if (suche.Matrikelnummer is null == (emails.Count == 0))
        {
            throw new ApiException(400, "suche_ungueltig", "Bitte entweder eine Matrikelnummer oder Mailadressen angeben.");
        }

        var treffer = suche.Matrikelnummer is { } nummer
            ? db.Ausleihen.Where(a => a.Matrikelnummer == nummer)
            : db.Ausleihen.Where(a => emails.Contains(a.Student!.Email.ToLower()));
        return Laden(treffer, suche.Alle, abbruch);
    }

    private static Task<List<AusleiheAntwort>> Laden(
        IQueryable<Ausleihe> ausleihen, bool alle, CancellationToken abbruch) =>
        ausleihen.Where(a => alle || a.Ende == null)
            .OrderByDescending(a => a.AusleihNr)
            .Select(AusleiheAntwort.Aus)
            .ToListAsync(abbruch);

    public sealed record Suche(
        int? Matrikelnummer = null,
        [property: Description("Groß- und Kleinschreibung ist egal.")] List<string?>? Emails = null,
        [property: Description("Auch beendete Ausleihen.")] bool Alle = false);
}
