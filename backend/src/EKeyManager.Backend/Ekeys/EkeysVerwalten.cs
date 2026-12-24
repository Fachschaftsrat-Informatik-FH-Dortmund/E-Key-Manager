using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using EKeyManager.Backend.Anmeldung;
using EKeyManager.Backend.Datenbank;
using EKeyManager.Backend.Infrastructure;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace EKeyManager.Backend.Ekeys;

public static class EkeysVerwalten
{
    public static void MapEkeysVerwalten(this IEndpointRouteBuilder api)
    {
        var admin = api.MapGroup("/ekeys").RequireAuthorization(Rollen.NurAdmin)
            .ProducesProblem(StatusCodes.Status409Conflict);
        admin.MapPost("", Anlegen).WithSummary("E-Key anlegen, immer im Bestand des FSR. Nur Admins.")
            .ProducesProblem(StatusCodes.Status400BadRequest);
        admin.MapPut("/{ekeyId}", Aendern).WithSummary("Berechtigung und Notiz ändern. Nur Admins.")
            .ProducesProblem(StatusCodes.Status400BadRequest).ProducesProblem(StatusCodes.Status404NotFound);
        admin.MapDelete("/{ekeyId}", Loeschen).WithSummary("E-Key ohne Ausleihen löschen. Nur Admins.")
            .ProducesProblem(StatusCodes.Status404NotFound);
    }

    private static async Task<Created<Ekey>> Anlegen(NeuerEkey neu, ClaimsPrincipal benutzer, EkeyDbContext db)
    {
        if (await db.Ekeys.AnyAsync(e => e.EkeyId == neu.EkeyId))
        {
            throw new ApiException(409, "ekey_vorhanden", "Diesen E-Key gibt es bereits.");
        }

        var ekey = new Ekey
        {
            EkeyId = neu.EkeyId,
            Besitzer = Besitzer.Fsr,
            Zustand = neu.Zustand,
            Berechtigung = neu.Berechtigung,
            Notiz = neu.Notiz,
        };
        db.Ekeys.Add(ekey);
        db.Vorgaenge.Add(new Vorgang(benutzer, VorgangArt.EkeyAngelegt, ekey.EkeyId));
        await db.SaveChangesAsync();
        return TypedResults.Created($"/api/ekeys/{Uri.EscapeDataString(ekey.EkeyId)}", ekey);
    }

    private static async Task<Ekey> Aendern(
        string ekeyId, EkeyAenderung aenderung, ClaimsPrincipal benutzer, EkeyDbContext db)
    {
        await using var transaktion = await db.Database.BeginTransactionAsync();
        var ekey = await db.EkeyFesthalten(ekeyId);
        ekey.Berechtigung = aenderung.Berechtigung;
        ekey.Notiz = aenderung.Notiz;
        db.Vorgaenge.Add(new Vorgang(benutzer, VorgangArt.EkeyGeaendert, ekeyId));
        await db.SaveChangesAsync();
        await transaktion.CommitAsync();
        return ekey;
    }

    private static async Task<NoContent> Loeschen(string ekeyId, ClaimsPrincipal benutzer, EkeyDbContext db)
    {
        await using var transaktion = await db.Database.BeginTransactionAsync();
        var ekey = await db.EkeyFesthalten(ekeyId);
        if (await db.Ausleihen.AnyAsync(a => a.EkeyId == ekeyId))
        {
            throw new ApiException(409, "ekey_hat_ausleihen", "Der E-Key hat Ausleihen und bleibt für den Nachweis erhalten.");
        }

        db.Ekeys.Remove(ekey);
        db.Vorgaenge.Add(new Vorgang(benutzer, VorgangArt.EkeyGeloescht, ekeyId));
        await db.SaveChangesAsync();
        await transaktion.CommitAsync();
        return TypedResults.NoContent();
    }

    public sealed record NeuerEkey(
        [RegularExpression(@"[^\s,/]{9}|[0-9]{5}", ErrorMessage = "Eine E-Key-ID hat neun Zeichen oder fünf Ziffern.")]
        string EkeyId,
        Berechtigung Berechtigung,
        Zustand Zustand = Zustand.Funktioniert,
        string? Notiz = null);

    public sealed record EkeyAenderung(
        Berechtigung Berechtigung,
        [property: Description("Ersetzt die bisherige Notiz, ohne Angabe wird sie gelöscht.")] string? Notiz = null);
}
