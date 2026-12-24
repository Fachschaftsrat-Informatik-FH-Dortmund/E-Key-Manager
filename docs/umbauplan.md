# Umbauplan E-Key-Manager

Stand: 23.12.2026 · Status: Entwurf zum Gegenlesen

> Dieses Repo ist öffentlich. Zugangsdaten, Personendaten und Details zu offenen
> Sicherheitslücken gehören nicht in dieses Dokument.

## 1. Ziel

Der E-Key-Manager bekommt aktuelle Frameworks, die Anmeldung über Authentik und ein
Backend, das zu den übrigen FSR-Diensten passt. Ausleihe, Rückgabe und Pfandbuchung
funktionieren dabei durchgehend weiter.

## 2. Entscheidungen

Getroffen in der Fragerunde am 23.12.2026.

| Thema | Entscheidung |
|---|---|
| Oberfläche | Angular bleibt und wird von 19 auf 22 gehoben |
| Backend | ASP.NET Core ersetzt Express. .NET 10, weil es die LTS-Version ist |
| Altes Backend | Keine Arbeiten mehr am Express-Code |
| Anmeldung | OIDC gegen `auth.fsrfb4.de`, Firebase entfällt |
| Rollen | Zwei: Ausgabe und Admin. Sperren dürfen beide, entsperren nur Admins |
| Sitzung | Neue Anmeldung nach 12 Stunden |
| Ausfall von Authentik | Ausgabe auf Papier, später nachtragen. Kein Notfallkonto |
| Sicherheit | Maßnahmen und Prüfliste im [Sicherheitskonzept](sicherheitskonzept.md) |
| Arbeit mit KI | Branches und PRs ohne Rückfrage, Merge nach Abschnitt 8 |
| Client-Zertifikat | Wird abgeschafft, Reihenfolge siehe Etappe 3 |
| Umstellung | Schrittweise |
| Betrieb | systemd-Dienst und GitHub-Workflow nach dem Muster von FSRaaS |
| Rückgabe | Ablauf wie heute: Key annehmen, im Tool abschließen, 25 € bar auszahlen |
| Rückmeldung | Persönlicher Bestätigungslink per Mail, Sperrung erst nach Freigabe durch einen Admin |
| Löschfrist | Einstellbar, zunächst ausgeschaltet. Den Wert beschließt der FSR |
| Neue Funktionen | Ausleihübersicht und Schnittstelle für die FB4-App |
| Nicht im Umfang | Befristung von FSR-Keys, Warteliste |

Die frühere Azure-Testdatenbank existiert nicht mehr. Produktiv ist PostgreSQL auf dem
FSR-Server.

## 3. Rollen

| Aktion | Ausgabe (`ekey-ausgabe`) | Admin (`ekey-admin`) |
|---|:---:|:---:|
| Bestand, Ausleihen und Verlauf ansehen | ja | ja |
| Ausleihen, zurücknehmen, Vertrag drucken | ja | ja |
| E-Keys anlegen, bearbeiten, löschen | nein | ja |
| Sperren | ja | ja |
| Entsperren, gesperrte Keys zurücknehmen | nein | ja |
| Rückmeldeaktion starten, Sperrungen freigeben | nein | ja |

Die Rechte prüft das Backend. Die Oberfläche blendet Aktionen nur aus. Konten ohne eine
der beiden Gruppen haben keinen Zugriff. Das ist wichtig, weil sich an Authentik
künftig auch Studierende anmelden können.

## 4. Zielbild

```text
Browser ── nginx (TLS) ─┬─ Angular 22 (statische Dateien)
                        └─ ASP.NET Core 10 (systemd, nur localhost)
                               ├─ PostgreSQL (gemeinsam mit der Kasse)
                               ├─ Authentik (Prüfung der Token)
                               └─ SMTP (Rückmeldung)
```

- `backend/`: ASP.NET Core mit EF Core, dazu ein Testprojekt
- `angular-frontend/`: bleibt an seinem Ort
- `deploy/`: systemd-Unit, nginx-Vorlage, Beispiel für die Env-Datei, Anleitung
- `restapi/` und `vertragseite/`: entfallen nach der Umstellung

Technische Festlegungen:

- **SSR entfällt.** Die Verwaltung liegt komplett hinter der Anmeldung.
- **Login im Browser:** Authorization Code mit PKCE über `angular-auth-oidc-client`.
- **`ngx-toastr` entfällt.** Die aktuelle Version unterstützt nur Angular 21. Ersatz sind
  die Toasts aus `ng-bootstrap`.
- **Geheimnisse** liegen nur in der Env-Datei auf dem Server und lokal in User Secrets.
- **Fehler** liefert die API einheitlich als Problem Details in JSON.

## 5. Kopplung an die Kasse

Kasse und E-Key-Manager teilen sich eine Datenbank. Beim Ausleihen, Zurückgeben und
Sperren schreiben Trigger und Funktionen in die Tabellen der Kasse. Diese Werte wertet
die Kasse aus, sie müssen deshalb exakt gleich bleiben:

| Vorgang | Tabelle | Id | Kategorie | Betrag |
|---|---|---|---|---|
| Ausleihe | `Einnahmen` | `E-Ekey-<ausleihnr>` | 4 | Pfand |
| Rückgabe | `Ausgaben` | `A-Ekey-<ausleihnr>` | 15 | Pfand |
| Sperrung | `Ausgaben` | `A-Ekey-<ausleihnr>` | 15 | 0 (Pfand einbehalten) |

Als Name steht jeweils die Matrikelnummer.

Regeln für den Umbau:

1. Die Trigger und Funktionen bleiben bis nach der Umstellung unverändert.
2. Die Tabellen der Kasse werden nie durch Migrationen des E-Key-Managers geändert.
3. Der E-Key-Manager bekommt eine **eigene Migrationstabelle**. Die Kasse nutzt bereits
   `__EFMigrationsHistory` in derselben Datenbank.
4. Die erste Migration übernimmt den vorhandenen Stand und legt nichts neu an.

## 6. Etappen

### Etappe 0: Vorbereitung

- [ ] Zugangsdaten erneuern
- [ ] Firebase-Einstellungen prüfen
- [ ] Verschlüsseltes Backup der Datenbank anlegen und das Einspielen testen
- [ ] Schema der Produktivdatenbank ohne Daten exportieren und mit `db.sql` abgleichen
- [ ] Lokal installieren: .NET-10-SDK und Node 24 (mindestens 24.15)
- [ ] In Authentik anlegen: Anwendung `ekey-manager`, Gruppen `ekey-ausgabe` und `ekey-admin`

### Etappe 1: Neues Backend

- [ ] Projekt mit Health-Endpunkt, Problem Details und Protokollierung ohne Personendaten
- [ ] EF-Modell auf dem vorhandenen Schema
- [ ] Alle heute genutzten Endpunkte für E-Keys, Studierende und Ausleihen
- [ ] Prüfung der Authentik-Token und der beiden Rollen
- [ ] Student und Ausleihe in **einer** Transaktion anlegen
- [ ] Ausleihe nur, wenn der Key beim FSR ist und funktioniert
- [ ] Datenbankregel: höchstens eine offene Ausleihe je E-Key. Vorher Bestand prüfen
- [ ] Vertragsdruck im Backend, ohne Personendaten in der URL, mit zwei Kopien
- [ ] OpenAPI-Beschreibung

Fertig, wenn Tests gegen ein echtes PostgreSQL (Testcontainers) alle Vorgänge und die
Buchungen aus Abschnitt 5 abdecken.

### Etappe 2: Angular 22, Authentik und Umstellung

- [ ] Firebase und SSR entfernen, danach 19 → 20 → 21 → 22 einzeln anheben
- [ ] Anmeldung, Abmeldung und Routen-Schutz über Authentik
- [ ] HTTP-Aufrufe aus den Komponenten in Services verlagern
- [ ] Eingabeprüfung für mehrere E-Key-IDs korrigieren
- [ ] Ausleihübersicht fertigstellen, Bearbeiten-Dialog wieder einbauen
- [ ] Die heute durchweg fehlschlagenden Tests ersetzen
- [ ] CI: Build, Tests und Paketprüfung bei jedem Pull Request
- [ ] Deployment nach dem Muster von FSRaaS
- [ ] Umschalten im Wartungsfenster, noch **mit** Client-Zertifikat

Der Rückweg ist das Zurückstellen von nginx auf die alten Dienste. Deshalb dürfen
Datenbankänderungen bis hierhin das alte Backend nicht stören.

### Etappe 3: Alte Dienste und Zertifikat abschalten

Das Zertifikat fällt erst weg, wenn alle Punkte erfüllt sind:

- [ ] Express, Vertragsserver und Firebase sind abgeschaltet
- [ ] MFA ist für beide E-Key-Gruppen Pflicht
- [ ] Rollenprüfung ist für jeden Endpunkt getestet
- [ ] Anfragen sind begrenzt, Sicherheits-Header sind gesetzt
- [ ] Zwei Wochen Betrieb ohne größere Störung

Danach `restapi/`, `vertragseite/` und `db.sql` aus dem Repo entfernen.

### Etappe 4: Rückmeldung per Mail

- [ ] Rückmeldeaktion je Semester mit Frist, Versand und Erinnerung
- [ ] Persönlicher Link: zufällig, befristet, nur als Hash gespeichert
- [ ] Bestätigung erst per Klick auf der Seite, weil Mailscanner Links automatisch öffnen
- [ ] Übersicht der fehlenden Rückmeldungen, Sperrung nach Freigabe durch einen Admin

### Etappe 5: Schnittstelle für die FB4-App

In FSRaaS als INT-014 vorgesehen.

- [ ] Vertrag mit FSRaaS abstimmen, dort als OpenSpec-Change
- [ ] Prüfung von Matrikelnummer und E-Key-Nummer, ohne zu verraten, welcher Wert falsch ist
- [ ] Status, Verlustmeldung und Semesterbestätigung
- [ ] Zugriff nur für das App-Backend über ein eigenes Dienstkonto

### Etappe 6: Löschkonzept und Pfandlogik

- [ ] Automatische Anonymisierung mit einstellbarer Frist, zunächst ausgeschaltet
- [ ] Pfandbuchung aus den Datenbank-Triggern ins Backend verlagern, mit denselben Tests

## 7. Offene Punkte

| Frage | Klärt | Nötig vor |
|---|---|---|
| Deckt sich die Produktivdatenbank mit `db.sql`? | IT | Etappe 1 |
| Das Abschaffen des Zertifikats weicht von der SSO-Roadmap ab. Trägt der FSR das mit? | FSR / IT | Etappe 3 |
| Welche Absenderadresse nutzt der Mailversand, und wer bekommt die Mail bei Sperrungen? | IT / FSR | Etappe 4 |
| Wie hoch ist die Löschfrist, und was gilt für Kassenbuchungen? | FSR | Etappe 6 |
| Zählt die Kasse einbehaltenes Pfand falsch, wenn jemand nach einer Sperrung erneut ausleiht? Sie ordnet nach Matrikelnummer statt nach Ausleihe zu | Kasse | unabhängig |

## 8. Arbeitsweise mit KI

Grundsatz: Claude Code plant, schreibt, testet, prüft und dokumentiert. Menschen
entscheiden Fachliches, vergeben Zugänge und geben riskante Schritte frei. Je besser die
automatischen Prüfungen sind, desto weniger muss jemand Code lesen. Deshalb kommen CI und
Tests vor den Funktionen.

### Aufgabenteilung

| Stufe | Was | Ablauf |
|---|---|---|
| A: KI allein | Tests, Refactoring, Angular-Updates, Oberfläche, Lese-Endpunkte, Dokumentation, Paketupdates ohne Hauptversionssprung | PR wird bei grüner CI automatisch gemergt |
| B: KI baut, Mensch gibt frei | Migrationen, Pfandbuchungen, Anmeldung und Rollen, Mailversand, Schnittstelle zur App, Workflows und Deployment | KI liefert PR mit Kurzfassung, Risiken und Testnachweis. Ein Mensch mergt |
| C: Mensch, KI bereitet vor | Passwörter, Authentik-Oberfläche, Server mit sudo, Umschalten, Mailversand an Studierende, Beschlüsse | KI schreibt Schritt-für-Schritt-Anleitung und Prüfbefehle |

Feste Grenzen für die KI:

- kein Zugriff auf Produktivdatenbank, Backups und Server-Zugangsdaten
- nur erfundene Testdaten, keine echten Namen oder Matrikelnummern in Prompts, Tests und Issues
- keine Änderung an Tabellen der Kasse
- bestehende Pfandtests nie anpassen, damit sie grün werden

### Einmalig einrichten

Stand 23.12.2026 fehlt all das im Repo.

- [ ] `CLAUDE.md` mit Befehlen, Architektur, Rollen, Kassenregeln und den Grenzen oben
- [ ] CI mit Build, Tests, Lint und Paketprüfung für Backend und Frontend
- [ ] Branch-Schutz für `main`: nur per PR und nur mit grüner CI. Ohne ihn darf es kein
      automatisches Mergen geben
- [ ] Secret Scanning mit Push Protection und Dependabot aktivieren
- [ ] GitHub-Umgebung `production` mit manueller Freigabe vor jedem Deployment
- [ ] Lokale Testumgebung per Docker: PostgreSQL mit erfundenen Daten und den
      Kassentabellen, dazu ein Test-Login. So kann die KI die Anwendung selbst im Browser bedienen

OpenSpec wie in FSRaaS ist hier nicht vorgesehen. Für ein Werkzeug dieser Größe reichen
dieser Plan, Issues mit Abnahmekriterien und Tests. Nur die Schnittstelle zur App läuft
in FSRaaS über einen OpenSpec-Change.

### Ablauf je Arbeitspaket

1. Ein Issue mit Abnahmekriterien, klein genug für einen PR
2. Eine neue Claude-Sitzung mit eigenem Worktree
3. Tests zuerst, dann Umsetzung, dann Prüfung im Browser mit Screenshots
4. Review durch eine zweite, unabhängige KI-Sitzung ohne Vorwissen
5. PR, CI, Korrekturen durch die KI
6. Merge nach Stufe A oder B

Backend-Pakete laufen nacheinander, weil sie dieselben Dateien berühren. Sobald der
OpenAPI-Vertrag steht, kann das Frontend parallel in einer zweiten Sitzung laufen. Mehr
als zwei gleichzeitige Schreib-Sitzungen lohnen sich bei dieser Projektgröße nicht.

### Schnitt von Etappe 1

| PR | Inhalt | Stufe |
|---|---|:---:|
| 1 | `CLAUDE.md`, Backend-Gerüst, Health-Endpunkt, CI | B |
| 2 | Test-Datenbank und Tests, die das **heutige** Verhalten der SQL-Funktionen festhalten | B |
| 3 | EF-Modell, eigene Migrationstabelle, Übernahme des Bestands | B |
| 4 | Authentik-Token und Rollen | B |
| 5 | Lese-Endpunkte und OpenAPI-Vertrag | A |
| 6 | Ausleihe und Rückgabe | B |
| 7 | E-Keys verwalten, sperren, entsperren | B |
| 8 | Vertragsdruck | A |

PR 2 ist der wichtigste: Er macht das Pfandverhalten messbar, bevor es jemand ändert.

### Freigaben kurz halten

- KI-PRs nennen oben, was sich für Nutzende ändert, was schiefgehen kann und was geprüft wurde.
- Bei Stufe B prüft der Mensch Verhalten und Testfälle, nicht jede Zeile.
- Freigaben gesammelt erledigen, zum Beispiel einmal am Tag.

### Offene Issues

| Etappe | Issues |
|---|---|
| 1 | #31 Fehlerbehandlung, #77 PATCH statt POST, #88 Ausleihe-Refactoring, #89 Vertragsdruck in die API |
| 2 | #32, #48, #84, #91 Ausleihübersicht und Verlauf, #58, #74 Navigation, #63 Rückfrage beim Sperren |
| 1 | #54 letzten Bearbeiter erfassen (Tabelle `vorgang`, PR 6 und 7), #82 E-Key über die Mailadresse finden und sperren (PR 7) |
| 4 | #42 Mail bei Verlust oder Sperrung, #90 Mailadresse beim Ausleihen verifizieren |

#42 und #90 warten auf den Mailversand aus Etappe 4.
