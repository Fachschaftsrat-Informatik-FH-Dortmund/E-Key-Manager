# Sicherheitskonzept E-Key-Manager

Stand: 24.12.2026 · Status: Entwurf zum Gegenlesen

Sollzustand nach dem Umbau, Etappen und PRs beziehen sich auf den [Umbauplan](umbauplan.md). Server und
Authentik betreibt die FSR-IT nach eigenem Plan. Offene Lücken gehören nicht hierher.

## 1. Was wir schützen und wovor

Schützenswert sind Name, Matrikelnummer und E-Mail der Studierenden, die Pfandbuchungen und der Nachweis, wer
welchen E-Key hat. Realistisch sind diese Fälle:

1. Ein ausgeschiedenes Mitglied behält Zugriff.
2. Studierende melden sich mit ihrem gültigen Authentik-Konto am Tool an.
3. Ein Token, Passwort oder Deploy-Schlüssel gelangt in falsche Hände.
4. Pfand wird falsch gebucht, oder niemand kann klären, wer gebucht hat.
5. Daten gehen verloren, zum Beispiel durch eine fehlerhafte Migration.
6. Personendaten landen in Logs, URLs oder im öffentlichen Repo.

## 2. Maßnahmen vor dem Livegang

### Anmeldung und Rollen (Fälle 1, 2) · PR 4

- **Ohne Gruppe kein Zugriff.** `DefaultPolicy` und `FallbackPolicy` verlangen beide `ekey-ausgabe` oder
  `ekey-admin`. Ein vergessener Rechte-Eintrag an einem neuen Endpunkt sperrt dann, statt zu öffnen.
  Ausgenommen sind nur die Health-Endpunkte.
- **Token vollständig prüfen:** Signatur, Ablauf, Issuer und Audience der Anwendung `ekey-manager`. So gilt
  ein Token der FB4-App hier nicht. Fehlt Issuer oder Audience in der Konfiguration, startet der Dienst nicht.
- **Ein Test über alle Routen**, auch künftige: ohne Token, ohne Gruppe und als Ausgabe.
- **In Authentik** ist die Anwendung an die beiden Gruppen gebunden, MFA ist für sie Pflicht. Erlaubt sind nur
  Authorization Code mit PKCE und Refresh, dazu exakte Redirect-URIs.
- **Beim Ausscheiden** Gruppen entziehen. Access-Token gelten höchstens 10 Minuten, danach fehlt die Gruppe im
  neuen Token. Auch die Zugänge zu GitHub und Server enden dann.

### Browser und nginx (Fall 3) · Etappe 2

- Token liegen im `sessionStorage`, dem Standard von `angular-auth-oidc-client`, und gehen nur an die eigene
  API. Refresh-Token gelten höchstens 12 Stunden, Abmelden widerruft sie.
- nginx setzt eine Content Security Policy: Skripte nur von der eigenen Domain, Verbindungen nur dorthin und
  zu `auth.fsrfb4.de`, keine Einbettung in fremde Seiten. Dazu HSTS und `nosniff`.
- nginx leitet nur `/api/` und `/health` weiter und begrenzt Anfragen je IP. Der Wert ist großzügig, weil sich
  im Hochschulnetz viele eine Adresse teilen.

### API und Pfand (Fall 4) · PR 6 und 7

- Das Backend bestimmt Pfandbetrag, Beginn und Ende selbst. Werte aus dem Browser dafür ignoriert es. Jeder
  Vorgang prüft den Zustand des Keys und läuft in einer Transaktion. Eine Ausleihe endet nur über Rückgabe
  oder Sperrung, nie über „Bearbeiten“.
- `backend/sql/konsistenzpruefung.sql` läuft vor und nach der Umstellung und danach einmal je Semester.
  Abweichungen klärt der FSR mit der Kasse.

### Nachvollziehbarkeit (Fall 4) · PR 6 und 7, Issue #54

- Eine Tabelle `vorgang` hält Zeit, Art, E-Key, Ausleihnummer sowie Kennung und Anzeigename des FSR-Mitglieds
  fest: für Ausleihe, Rückgabe, Sperren, Entsperren und Änderungen an E-Keys und Studierenden. Sie wird in
  derselben Transaktion geschrieben, ohne Daten der Studierenden.

### Datenbankrechte (Fälle 3 bis 5) · vor der Umstellung

Der Dienst bekommt eine eigene Rolle. Trigger und Funktionen laufen mit den Rechten des Aufrufers, deshalb
braucht sie Zugriff auf die Kasse, dort aber nur `INSERT`:

| Tabelle | Rechte des Dienstes |
|---|---|
| `ekey` | lesen, einfügen, ändern, löschen |
| `student`, `ausleihe` | lesen, einfügen, ändern |
| `vorgang` | lesen, einfügen |
| `Einnahmen`, `Ausgaben` | nur einfügen |

Damit kann der Dienst Buchungen und Protokoll weder ändern noch löschen und kein Schema umbauen. Migrationen
startet ein Mensch mit der Eigentümer-Rolle über `migrieren`. Die Rechte stehen als wiederholbares Skript in
`deploy/`, und die Datenbanktests laufen mit dieser Rolle.

### Geheimnisse und Deployment (Fall 3) · Etappe 2

- Geheimnisse stehen nur in der Env-Datei auf dem Server (`root`, Modus 600), eine Kopie im Passwortmanager
  des FSR. Beim Umstieg entstehen alle neu, nichts wird vom alten Dienst übernommen.
- `main` nimmt nur Pull Requests mit grüner CI an. Ausgeliefert wird nur nach einem **Push auf `main`**, nie
  aus einem Pull-Request-Lauf, und erst nach Freigabe in der Umgebung `production`. Der Deploy-Schlüssel ist
  ein Secret dieser Umgebung.
- Der Deploy-Nutzer darf per `sudo` genau ein Skript ausführen, das `root` gehört. Der Dienst läuft als
  eigener Nutzer ohne Login und kann seine Programmdateien nicht ändern.
- Secret Scanning mit Push Protection und Dependabot sind an, die GitHub-Organisation verlangt
  Zwei-Faktor-Anmeldung.

### Datenschutz und Backup (Fälle 5, 6)

- Keine Personendaten in Logs, Fehlermeldungen und URLs. Weil nginx vollständige URLs
  protokolliert, stehen Matrikelnummern im Body und nie in Pfad oder Query. Tests und Issues nutzen nur erfundene Daten.
- Die Datenbank ist Teil der täglichen, verschlüsselten Server-Sicherung außerhalb des Servers. Vor jeder
  Migration gibt es zusätzlich ein Backup. Das Einspielen wird vor dem Livegang und einmal je Semester auf
  einer Kopie geübt. Zurückspielen setzt auch die Kasse zurück, also nur nach Absprache.

## 3. Später

**Anonymisierung (Etappe 6).** Zunächst aus, der FSR beschließt die Frist. Matrikelnummern in Kassenbuchungen
erfasst sie nicht, dafür gelten die Fristen der Kasse.

**Bestätigungslink (Etappe 4).** Der Link enthält 32 zufällige Bytes, gespeichert wird nur der SHA-256-Hash.
Er gilt bis zum Ende der Rückmeldefrist und nur für eine Ausleihe. Das Token steht hinter `#`, erscheint so in
keinem Server-Log und wird erst beim Klick per POST gesendet. Die Seite zeigt keine Personendaten, und der
Link kann nur bestätigen. Dieser Endpunkt ist ohne Anmeldung erreichbar und hat eine eigene Anfragegrenze.

**App-Schnittstelle (Etappe 5).** Das App-Backend meldet sich mit einem Dienstkonto über einen **eigenen**
Authentik-Provider an. Sein Token gilt nur für die Endpunkte der App, und Token der Oberfläche gelten dort
nicht. nginx leitet diese Endpunkte nicht nach außen weiter. Fehlversuche begrenzt das App-Backend je Konto,
weil der E-Key-Manager nur einen einzigen Aufrufer sieht.

## 4. Prüfliste

Vor dem Umschalten (Etappe 2):

- [ ] Routentest ist grün. Ein echtes Konto ohne Gruppe kommt nicht hinein, ein Token der FB4-App bekommt 401
- [ ] Der Dienst läuft mit eigener Datenbankrolle, ein `UPDATE` auf `Ausgaben` wird abgelehnt
- [ ] Backup auf einer Kopie eingespielt, Konsistenzprüfung ohne ungeklärte Abweichungen
- [ ] Alle Geheimnisse sind neu, die Env-Datei ist nur für `root` lesbar
- [ ] Branch-Schutz, Freigabe für `production` und Secret Scanning sind aktiv
- [ ] Nach einer Testausleihe stehen in Journal und nginx-Log keine Personendaten

Zusätzlich, bevor das Client-Zertifikat wegfällt (Etappe 3):

- [ ] Express, Vertragsserver und Firebase sind abgeschaltet, ihre Zugangsdaten widerrufen
- [ ] MFA greift: Ein Testkonto in `ekey-ausgabe` kommt ohne zweiten Faktor nicht hinein
- [ ] CSP, HSTS und Anfragegrenze sind von außen nachgewiesen
- [ ] Zwei Wochen Betrieb ohne größere Störung

## 5. Bewusst nicht

- **Eigene Benutzerverwaltung oder Notfallkonto:** Ein zweiter Login wäre eine zweite Lücke. Fällt Authentik
  aus, wird auf Papier ausgegeben und später nachgetragen.
- **Backend-for-Frontend mit Cookies:** Es hielte Token ganz aus dem Browser heraus. Bei wenigen Nutzern,
  strenger CSP und kurzen Laufzeiten lohnt der Umbau nicht.
- **Sofortige Token-Sperre:** Zehn Minuten Restlaufzeit sind vertretbar.
- **WAF, SIEM, Vault:** Niemand im Team könnte sie dauerhaft betreuen.

## 6. Bei einem Vorfall

1. **Eindämmen:** Betroffenes Konto in Authentik deaktivieren, im Zweifel den Dienst stoppen.
2. **Sichern:** Logs und einen Datenbank-Dump aufheben, bevor jemand aufräumt.
3. **Melden:** Vorstand und FSR-IT sofort informieren, bei Personendaten auch die oder den
   Datenschutzbeauftragten der FH. Eine nötige Meldung an die Aufsicht muss binnen 72 Stunden erfolgen.
4. **Erneuern:** Alle möglicherweise betroffenen Geheimnisse ersetzen, nicht nur löschen. Was einmal im
   öffentlichen Repo stand, gilt als bekannt.
5. **Prüfen:** Tabelle `vorgang` und Konsistenzprüfung durchsehen, Ursache beheben, dann neu starten.
