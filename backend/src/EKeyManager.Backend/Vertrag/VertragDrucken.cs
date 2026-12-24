using System.ComponentModel.DataAnnotations;
using System.Text;
using System.Text.Encodings.Web;
using EKeyManager.Backend.Ausleihen;

namespace EKeyManager.Backend.Vertrag;

/// <summary>
/// Leihvertrag als druckfertige HTML-Seite, ersetzt <c>vertragseite/</c>. Gedruckt wird vor der
/// Ausleihe, deshalb kommen die Angaben aus der Anfrage und nicht aus der Datenbank.
/// </summary>
public static class VertragDrucken
{
    public static void MapVertragDrucken(this IEndpointRouteBuilder api) =>
        api.MapPost("/vertrag", (Vertragsdaten daten) => Results.Content(Seite(daten), "text/html", Encoding.UTF8))
            .WithSummary("Leihvertrag als HTML mit zwei Exemplaren auf je einer A4-Seite.")
            .Produces<string>(StatusCodes.Status200OK, "text/html")
            .ProducesProblem(StatusCodes.Status400BadRequest);

    private static string Seite(Vertragsdaten daten) => $$"""
        <!DOCTYPE html>
        <html lang="de">
        <head>
        <meta charset="utf-8">
        <title>Vertrag zur E-Key-Ausgabe</title>
        <style>
        @page { size: A4; margin: 12mm }
        body { margin: 0; font: 9.5pt/1.3 sans-serif; color: #000 }
        section + section { break-before: page }
        h1 { font-size: 15pt; margin: 0 0 3mm }
        p { margin: 2mm 0 }
        h2 { font-size: 11pt; margin: 3mm 0 1mm; text-align: center }
        .exemplar { float: right; font-size: 9pt }
        ol, ul { margin: 0; padding-left: 6mm }
        li { margin-bottom: 1mm }
        fieldset { margin: 2mm 0; border: 1px solid #000 }
        dl { display: grid; grid-template-columns: 1fr 1fr; gap: 2mm 6mm; margin: 0 }
        dt { font-size: 9pt }
        dd { margin: 0; font-weight: bold; overflow-wrap: anywhere }
        .unterschrift { width: 90mm; margin-top: 12mm; border-top: 1px solid #000; font-size: 9pt }
        .trennung { margin: 4mm 0 0; border-top: 2px dotted #000; padding-top: 1mm; text-align: center; font-size: 9pt }
        </style>
        </head>
        <body>
        {{Exemplar(daten, "Exemplar für den Fachschaftsrat")}}
        {{Exemplar(daten, "Exemplar für die ausleihende Person")}}
        </body>
        </html>
        """;

    private static string Exemplar(Vertragsdaten daten, string bezeichnung)
    {
        var (matrikelnummer, vorname, nachname, email) = daten.Student.Bereinigt();
        return $"""
            <section>
            <p class="exemplar">{bezeichnung}</p>
            <h1>Vertrag zur E-Key-Ausgabe</h1>
            <ol>
            <li><strong>Leihdauer</strong><br>Der elektronische Schlüssel (E-Key) wird bis zum Ende des laufenden Semesters ausgegeben. Nach einem Semester schickt der Fachschaftsrat eine Mail an die Inhaber, die zur Verlängerung oder Abgabe auffordert. Als E-Mail-Adresse wird nur der studentische Account (...@stud.fh-dortmund.de) akzeptiert. Nach einer Leihdauer von 6 Semestern wird die Vorlage einer aktuellen Studienbescheinigung verlangt.</li>
            <li><strong>Pfand</strong><br>Es wird ein Pfand von 25,00 € erhoben. Bei Verlust oder fehlender Rückmeldung auf die o.g. Mail wird das Pfand einbehalten und der E-Key gesperrt. Bei rechtzeitiger Rückgabe wird das Pfand erstattet.</li>
            </ol>
            <h2>Allgemeine Hinweise</h2>
            <ul>
            <li><strong>Haftung</strong><br>Es wird jede Aktion der E-Keys protokolliert. Wird ein Raum unverschlossen vorgefunden und/oder es fehlt Inventar, behalten wir uns vor, den E-Key sperren zu lassen, das Pfand einzubehalten und entsprechende Stellen zwecks Erstattungsforderungen zu informieren.</li>
            <li><strong>Verlust</strong><br>Der Verlust eines E-Keys muss unverzüglich dem Fachschaftsrat gemeldet werden!</li>
            </ul>
            <fieldset>
            <legend>Angaben zur Person</legend>
            <dl>
            <div><dt>Vorname</dt><dd>{Html(vorname)}</dd></div>
            <div><dt>Nachname</dt><dd>{Html(nachname)}</dd></div>
            <div><dt>Matrikel-Nr.</dt><dd>{matrikelnummer}</dd></div>
            <div><dt>FH E-Mail</dt><dd>{Html(email)}</dd></div>
            </dl>
            </fieldset>
            <p class="unterschrift">Datum, Unterschrift</p>
            <p>Mit meiner Unterschrift bestätige ich, dass ich die oben aufgeführten Punkte gelesen, verstanden und akzeptiert habe. Ich wurde aufgeklärt, dass meine personenbezogenen Daten im Rahmen der Schlüsselverwaltung gespeichert, genutzt und verarbeitet werden und zwingend für den Betrieb des Verleihs benötigt werden. Des Weiteren bestätige ich den Empfang eines E-Keys.</p>
            <p class="trennung">Vom Fachschaftsrat auszufüllen</p>
            <h2>Ausgabe</h2>
            <fieldset>
            <legend>E-Key ausgegeben und Pfand kassiert</legend>
            <p>&#x25a2; Studierendenausweis geprüft (E-Keys nur für FB4-Angehörige!)</p>
            <dl>
            <div><dt>Schlüssel-Nr.</dt><dd>{Html(daten.EkeyId)}</dd></div>
            <div><p class="unterschrift" style="width: auto">Datum, Unterschrift, Stempel</p></div>
            </dl>
            </fieldset>
            <h2>Rücknahme</h2>
            <fieldset>
            <legend>E-Key angenommen und Pfand ggf. ausgezahlt</legend>
            <p class="unterschrift">Datum, Unterschrift, Stempel</p>
            </fieldset>
            </section>
            """;
    }

    private static string Html(string text) => HtmlEncoder.Default.Encode(text);

    public sealed record Vertragsdaten([Required(ErrorMessage = "Die E-Key-ID fehlt.")] string EkeyId, StudentEingabe Student);
}
