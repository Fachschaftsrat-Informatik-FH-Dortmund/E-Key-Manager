using EKeyManager.Backend.Ausleihen;
using EKeyManager.Backend.Datenbank;
using EKeyManager.Backend.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace EKeyManager.Backend.Ekeys;

public static class EkeysLesen
{
    public static void MapEkeysLesen(this IEndpointRouteBuilder api)
    {
        api.MapGet("/ekeys", Alle).WithSummary("Ganzer Bestand, nach E-Key-ID sortiert.");
        api.MapGet("/ekeys/{ekeyId}", Einer).WithSummary("Ein E-Key mit allen Ausleihen und Vorgängen, neueste zuerst.")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static Task<List<Ekey>> Alle(EkeyDbContext db, CancellationToken abbruch) =>
        db.Ekeys.AsNoTracking().OrderBy(e => e.EkeyId).ToListAsync(abbruch);

    private static async Task<EkeyMitVerlauf> Einer(string ekeyId, EkeyDbContext db, CancellationToken abbruch)
    {
        var ekey = await db.Ekeys.AsNoTracking().SingleOrDefaultAsync(e => e.EkeyId == ekeyId, abbruch)
            ?? throw new ApiException(404, "ekey_unbekannt", "Diesen E-Key gibt es nicht.");
        var ausleihen = await db.Ausleihen.Where(a => a.EkeyId == ekeyId)
            .OrderByDescending(a => a.AusleihNr).Select(AusleiheAntwort.Aus).ToListAsync(abbruch);
        var vorgaenge = await db.Vorgaenge.Where(v => v.EkeyId == ekeyId).OrderByDescending(v => v.VorgangNr)
            .Select(v => new VorgangAntwort(v.Zeit, v.Art, v.AusleihNr, v.BenutzerName)).ToListAsync(abbruch);
        return new EkeyMitVerlauf(ekey, ausleihen, vorgaenge);
    }

    public sealed record EkeyMitVerlauf(Ekey Ekey, List<AusleiheAntwort> Ausleihen, List<VorgangAntwort> Vorgaenge);

    public sealed record VorgangAntwort(DateTimeOffset Zeit, VorgangArt Art, int? AusleihNr, string BenutzerName);
}
