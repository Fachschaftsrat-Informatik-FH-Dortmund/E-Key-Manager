using System.Security.Claims;
using System.Text.Json.Serialization;

namespace EKeyManager.Backend.Datenbank;

public enum VorgangArt
{
    [JsonStringEnumMemberName("ausleihe")]
    Ausleihe,
    [JsonStringEnumMemberName("rueckgabe")]
    Rueckgabe,
    [JsonStringEnumMemberName("sperrung")]
    Sperrung,
    [JsonStringEnumMemberName("entsperrung")]
    Entsperrung,
    [JsonStringEnumMemberName("gesperrt_zurueckgenommen")]
    GesperrtZurueckgenommen,
    [JsonStringEnumMemberName("ekey_angelegt")]
    EkeyAngelegt,
    [JsonStringEnumMemberName("ekey_geaendert")]
    EkeyGeaendert,
    [JsonStringEnumMemberName("ekey_geloescht")]
    EkeyGeloescht,
    [JsonStringEnumMemberName("student_geaendert")]
    StudentGeaendert,
}

/// <summary>
/// Wer hat wann was getan (Issue 54). Entsteht in derselben Transaktion wie die Änderung, wird
/// nie geändert und enthält keine Daten der Studierenden.
/// </summary>
public sealed class Vorgang
{
    private Vorgang()
    {
    }

    public Vorgang(ClaimsPrincipal benutzer, VorgangArt art, string ekeyId, int? ausleihNr = null)
    {
        Art = art;
        EkeyId = ekeyId;
        AusleihNr = ausleihNr;
        BenutzerId = benutzer.FindFirstValue("sub")
            ?? throw new InvalidOperationException("Das Token enthält keine Benutzerkennung.");
        BenutzerName = benutzer.Identity?.Name ?? "";
    }

    public long VorgangNr { get; private set; }

    /// <summary>Setzt die Datenbank.</summary>
    public DateTimeOffset Zeit { get; private set; }

    public VorgangArt Art { get; private set; }

    public string EkeyId { get; private set; } = "";

    public int? AusleihNr { get; private set; }

    public string BenutzerId { get; private set; } = "";

    public string BenutzerName { get; private set; } = "";
}
