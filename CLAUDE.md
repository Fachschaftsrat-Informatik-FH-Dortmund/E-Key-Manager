# E-Key-Manager

Verwaltet Ausleihe, Rückgabe, Sperrung und 25 € Pfand für elektronische Schlüssel des
Fachschaftsrats Informatik (FH Dortmund). Das Repo wird umgebaut, maßgeblich ist
[docs/umbauplan.md](docs/umbauplan.md). Antworten, Doku und Commits auf Deutsch.

**Das Repo ist öffentlich.** Keine Zugangsdaten, Personendaten oder Details zu offenen
Sicherheitslücken in Code, Commits, Issues oder PR-Texten.

## Struktur

| Ordner | Inhalt |
|---|---|
| `backend/` | Neues Backend, ASP.NET Core auf .NET 10, mit xUnit-Tests |
| `angular-frontend/` | Oberfläche, derzeit Angular 19 mit Firebase und SSR |
| `restapi/`, `vertragseite/`, `db.sql` | Altbestand, produktiv im Einsatz. **Nicht ändern**, entfällt nach der Umstellung |

## Befehle

```sh
cd backend
dotnet build
dotnet test                                       # Datenbanktests brauchen laufendes Docker
dotnet test --project tests/EKeyManager.Backend.Tests   # ohne Docker
dotnet run --project src/EKeyManager.Backend      # http://localhost:5080/health
dotnet restore -p:PaketpruefungVerbindlich=true   # Paketprüfung wie in der CI

cd angular-frontend
npm ci
npm run build
```

`npm test` im Frontend ist keine brauchbare Prüfung: Alle 10 Karma-Tests scheitern an
fehlenden Providern. Nicht reparieren, Etappe 2 ersetzt sie.

## Zielarchitektur

nginx liefert Angular 22 als statische Dateien aus und leitet API-Aufrufe an ASP.NET Core
weiter (systemd, nur localhost). Das Backend nutzt PostgreSQL gemeinsam mit der
Kassenanwendung, prüft Token von Authentik (`auth.fsrfb4.de`, OIDC) und versendet Mail per SMTP.
Firebase und SSR entfallen.

Regeln im Backend:

- Fehler immer als Problem Details mit `code`. Fachliche Fehler als `ApiException` werfen.
- Keine Personendaten in Logs, Fehlermeldungen und URLs. Ausnahmen nie direkt an den Logger
  geben, ihr Text kann Daten enthalten.
- Geheimnisse nur in Umgebungsvariablen oder User Secrets, nie in `appsettings*.json`.

## Rollen

| Aktion | `ekey-ausgabe` | `ekey-admin` |
|---|:---:|:---:|
| Ansehen, ausleihen, zurücknehmen, Vertrag drucken | ja | ja |
| E-Keys anlegen, bearbeiten, löschen | nein | ja |
| Sperren | ja | ja |
| Entsperren, gesperrte Keys zurücknehmen | nein | ja |
| Rückmeldeaktion starten, Sperrungen freigeben | nein | ja |

Das Backend prüft die Rechte, die Oberfläche blendet nur aus. Ohne eine der Gruppen gibt es
keinen Zugriff, denn an Authentik können sich künftig auch Studierende anmelden.

## Kasse

Trigger und Funktionen schreiben in Tabellen der Kasse. Diese Werte müssen exakt gleich bleiben:

| Vorgang | Tabelle | Id | Kategorie | Betrag |
|---|---|---|---|---|
| Ausleihe | `Einnahmen` | `E-Ekey-<ausleihnr>` | 4 | Pfand |
| Rückgabe | `Ausgaben` | `A-Ekey-<ausleihnr>` | 15 | Pfand |
| Sperrung | `Ausgaben` | `A-Ekey-<ausleihnr>` | 15 | 0 (Pfand einbehalten) |

Als Name steht jeweils die Matrikelnummer.

1. Trigger und Funktionen bleiben bis nach der Umstellung unverändert.
2. Migrationen ändern nie Tabellen der Kasse.
3. Der E-Key-Manager nutzt eine eigene Migrationstabelle. `__EFMigrationsHistory` gehört der Kasse.
4. `backend/tests/EKeyManager.Datenbank.Tests` hält das heutige Verhalten von `db.sql` gegen
   echtes PostgreSQL fest. `PfandbuchungTests` nie anpassen. `BekannteLueckenTests` nennt die
   Fälle, die das neue Backend verhindern muss.
5. Die erste Migration übernimmt den vorhandenen Stand und legt nichts neu an.

## Grenzen für die KI

- Kein Zugriff auf Produktivdatenbank, Backups und Server-Zugangsdaten.
- Nur erfundene Testdaten, keine echten Namen oder Matrikelnummern in Prompts, Tests und Issues.
- Keine Änderung an Tabellen der Kasse.
- Bestehende Pfandtests nie anpassen, damit sie grün werden.

| Stufe | Was | Merge |
|---|---|---|
| A | Tests, Refactoring, Angular-Updates, Oberfläche, Lese-Endpunkte, Doku, Paketupdates ohne Hauptversionssprung | automatisch bei grüner CI, sobald `main` geschützt ist |
| B | Migrationen, Pfandbuchungen, Anmeldung und Rollen, Mailversand, App-Schnittstelle, Workflows, Deployment | durch einen Menschen |
| C | Passwörter, Authentik-Oberfläche, Server mit sudo, Umschalten, Mails an Studierende, Beschlüsse | macht ein Mensch, die KI schreibt Anleitung und Prüfbefehle |

PR-Texte nennen oben: was sich ändert, was schiefgehen kann, was geprüft wurde.
