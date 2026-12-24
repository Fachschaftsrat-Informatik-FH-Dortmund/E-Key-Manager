# Auslieferung und Betrieb

Für Menschen mit `sudo` auf dem Server. Die Abschnitte 1 bis 3 sind einmalig und stören den laufenden
Betrieb nicht. Erst Abschnitt 4 schaltet um.

| Datei | Zweck |
|---|---|
| [authentik.md](authentik.md) | Anwendung und Gruppen in Authentik |
| [datenbankrolle.sql](datenbankrolle.sql) | Datenbankrolle des Dienstes |
| [ekey-manager.service](ekey-manager.service) | systemd-Unit |
| [ekey-manager.env.example](ekey-manager.env.example) | Vorlage für Geheimnisse |
| [nginx-ekey-manager.conf](nginx-ekey-manager.conf) | nginx mit CSP, HSTS und Anfragegrenze |
| [ausliefern.sh](ausliefern.sh) | installiert ein Paket und schaltet um |

Auf dem Server liegt alles unter `/opt/ekey-manager`: `versionen/` enthält die letzten fünf Stände,
`aktuell` zeigt auf den aktiven. Alles gehört `root`, der Dienst kann seine Dateien nicht ändern.

## 1. Server einrichten

Voraussetzung ist die Laufzeit `Microsoft.AspNetCore.App 10.x`:

```sh
dotnet --list-runtimes
```

Fehlt sie, unter Ubuntu `sudo apt-get install aspnetcore-runtime-10.0`. Port 5110 muss frei sein
(`ss -ltn | grep 5110` bleibt leer), sonst in Unit, nginx-Vorlage und `ausliefern.sh` ändern.

Nutzer und Dateien anlegen, ausgeführt in einem Checkout von `main`:

```sh
sudo useradd --system --no-create-home --shell /usr/sbin/nologin ekey-manager
sudo install -d -m 755 /opt/ekey-manager
sudo install -d -m 700 /etc/ekey-manager
sudo install -m 600 deploy/ekey-manager.env.example /etc/ekey-manager/ekey-manager.env
sudo install -m 644 deploy/ekey-manager.service /etc/systemd/system/
sudo install -m 755 deploy/ausliefern.sh /usr/local/sbin/ekey-ausliefern
sudo systemctl daemon-reload
sudo systemctl enable ekey-manager
```

`ausliefern.sh`, Unit und nginx-Vorlage liefert der Workflow nicht mit aus. Nach Änderungen daran die
betroffene Zeile erneut ausführen.

## 2. Zugang für GitHub

Ein eigener Nutzer, dessen Schlüssel nur das Auslieferungsskript starten kann:

```sh
sudo useradd --system --create-home --shell /bin/bash ekey-deploy
echo 'ekey-deploy ALL=(root) NOPASSWD: /usr/local/sbin/ekey-ausliefern ""' | sudo tee /etc/sudoers.d/ekey-deploy
sudo chmod 440 /etc/sudoers.d/ekey-deploy
sudo visudo -c
```

Schlüssel auf dem eigenen Rechner erzeugen, ohne Passphrase:

```sh
ssh-keygen -t ed25519 -N "" -C ekey-deploy -f ekey-deploy
```

Den Inhalt von `ekey-deploy.pub` auf dem Server hinter diese Einschränkung setzen, alles in einer Zeile in
`/home/ekey-deploy/.ssh/authorized_keys` (Ordner 700, Datei 600, Eigentümer `ekey-deploy`):

```text
restrict,command="sudo /usr/local/sbin/ekey-ausliefern" ssh-ed25519 AAAA... ekey-deploy
```

In GitHub unter *Settings → Environments* die Umgebung `production` anlegen, **bevor** der Workflow das erste
Mal läuft. Sonst legt GitHub sie ohne Schutz an.

- *Required reviewers*: mindestens eine Person
- *Deployment branches*: nur `main`
- Drei Secrets **in dieser Umgebung**, nicht im Repo:

| Secret | Wert |
|---|---|
| `DEPLOY_SSH_KEY` | Inhalt von `ekey-deploy`, danach die Datei löschen |
| `DEPLOY_ZIEL` | `ekey-deploy@<Server>` |
| `DEPLOY_KNOWN_HOSTS` | Ausgabe von `ssh-keyscan -t ed25519 <Server>`. Den Fingerabdruck auf dem Server vergleichen: `ssh-keygen -lf /etc/ssh/ssh_host_ed25519_key.pub` |

## 3. Vorbereiten und prüfen

1. Authentik nach [authentik.md](authentik.md) einrichten. Verlangt die Authentik-Version auch Adressen für
   die Rückkehr nach dem Abmelden, dort ebenfalls `https://admin.ekey.fsrfb4.de/` eintragen.
2. Backup der Datenbank anlegen und auf einer Kopie einspielen. Das Schema der Produktivdatenbank mit
   `db.sql` vergleichen.
3. *Actions → Ausliefern → Run workflow* auf `main` starten und freigeben. Ohne Datenbank meldet das Skript
   eine Warnung, das ist hier richtig. Den Dienst sieht noch niemand, nginx zeigt weiter auf die alten.
4. Auf dem Server: `curl -fsS http://127.0.0.1:5110/health`
5. Die nginx-Vorlage nach `/etc/nginx/sites-available/ekey-manager.conf` kopieren und anpassen: Pfade der
   Zertifikate, dazu die Zeilen für das Client-Zertifikat aus der bisherigen Konfiguration. Noch **nicht**
   aktivieren.

## 4. Umschalten

Im Wartungsfenster, etwa 30 Minuten. Währenddessen E-Keys auf Papier ausgeben.

1. Alte Oberfläche für alle sperren, damit niemand während der Migration bucht. Das geht mit dem
   Abschalten der alten nginx-Site: Link in `sites-enabled` entfernen, `sudo nginx -t && sudo systemctl reload nginx`.
2. Frisches Backup anlegen.
3. Konsistenzprüfung ausführen und das Ergebnis aufheben. `mehrere_offene_ausleihen` muss vor der Migration
   bereinigt sein:

   ```sh
   sudo -u postgres psql -d <Datenbank> -f backend/sql/konsistenzpruefung.sql
   ```

4. Migration mit der Rolle ausführen, der die Tabellen gehören. Ein Passwort ist über den lokalen Socket
   nicht nötig:

   ```sh
   cd /opt/ekey-manager/aktuell/backend
   sudo -u postgres env "ConnectionStrings__Ekey=Host=/var/run/postgresql;Database=<Datenbank>;Username=postgres;Options=-c role=<Eigentümer>" dotnet EKeyManager.Backend.dll migrieren
   ```

5. Datenbankrolle nach der Anleitung in [datenbankrolle.sql](datenbankrolle.sql) anlegen und prüfen. Ein
   Passwort nur aus Buchstaben und Ziffern vermeidet Ärger mit Sonderzeichen: `openssl rand -hex 24`.
6. Datenbank und Passwort in `/etc/ekey-manager/ekey-manager.env` eintragen, Kopie in den Passwortmanager.
   Dann `sudo systemctl restart ekey-manager` und `curl -fsS http://127.0.0.1:5110/health/datenbank`.
7. Neue nginx-Site aktivieren:

   ```sh
   sudo ln -s ../sites-available/ekey-manager.conf /etc/nginx/sites-enabled/
   sudo nginx -t && sudo systemctl reload nginx
   ```

8. Prüfen:
   - Anmelden als Ausgabe und als Admin. Ein Konto ohne Gruppe kommt nicht hinein
   - Eine Testausleihe mit Vertragsdruck, danach die Rückgabe. In der Kasse stehen beide Buchungen
   - Abmelden führt zurück auf die Anmeldeseite
   - In `journalctl -u ekey-manager` und im nginx-Log stehen weder Namen noch Matrikelnummern
   - Konsistenzprüfung erneut ausführen und mit Schritt 3 vergleichen
   - Die übrigen Punkte der Prüfliste im [Sicherheitskonzept](../docs/sicherheitskonzept.md)

Die alten Dienste laufen weiter, bis Etappe 3 sie abschaltet.

## 5. Rückweg auf den alten Betrieb

Die alten Dienste arbeiten auf derselben Datenbank weiter, auch nach der Migration. Es genügt nginx:

```sh
sudo rm /etc/nginx/sites-enabled/ekey-manager.conf
sudo ln -s ../sites-available/<alte Site> /etc/nginx/sites-enabled/
sudo nginx -t && sudo systemctl reload nginx
sudo systemctl stop ekey-manager
```

Buchungen aus der neuen Oberfläche bleiben erhalten. Das Backup nur im Notfall einspielen, es setzt auch die
Kasse zurück. Alte Oberflächen im Browser einmal mit Strg+F5 neu laden.

## 6. Laufender Betrieb

- **Ausliefern:** *Actions → Ausliefern → Run workflow*. Soll jeder Push auf `main` eine Auslieferung zur
  Freigabe vorlegen, unter *Settings → Secrets and variables → Actions → Variables* `AUSLIEFERN_NACH_PUSH`
  auf `ja` setzen. Bis dahin startet nichts von selbst.
- **Schlägt eine Auslieferung fehl,** läuft der vorherige Stand von selbst weiter.
- **Einen Stand zurück:** `sudo ekey-ausliefern zurueck`
- **Migrationen** laufen nie automatisch. Bringt ein Stand eine mit, vorher Backup, danach Schritt 4 aus
  Abschnitt 4 und `datenbankrolle.sql` erneut ausführen.
- **Protokoll:** `journalctl -u ekey-manager -f`
- **Neue Geheimnisse:** in der Env-Datei ändern, dann `sudo systemctl restart ekey-manager`.
