# EKeyManager

Mockup: [E-Key-ManagerV1.2.pdf](https://github.com/tobi-blazor/E-Key-Manager/files/14649310/E-Key-ManagerV1.2.pdf)

in angular frontent:
- npm install
- npm run anmeldung (Test-Anmeldung statt Authentik, läuft nur lokal)
- npm start, dann http://localhost:4200. Aufrufe an /api/ gehen an das neue Backend auf Port 5080
- Das Backend muss dafür der Test-Anmeldung vertrauen. Vor dem Start als Umgebungsvariablen setzen:
  `Authentik__Issuer=http://localhost:5090/application/o/ekey-manager/` und `Authentication__Schemes__Bearer__RequireHttpsMetadata=false`
- Tests: npm test
- Node 24.15 oder neuer (Angular 22 läuft nicht mit Node 20)

restapi backend
- npm install
- node server.js

vertragseite
- npm install
- node app.js

backend (neu, ASP.NET Core auf .NET 10)
- ersetzt schrittweise `restapi`, siehe [Umbauplan](docs/umbauplan.md). Bisher nur `/health`
- Voraussetzung: [.NET-10-SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- cd backend
- dotnet run --project src/EKeyManager.Backend
- Prüfen: http://localhost:5080/health
- Tests: dotnet test (die Datenbanktests brauchen laufendes Docker)
- Widersprüche im Datenbestand suchen: [konsistenzpruefung.sql](backend/sql/konsistenzpruefung.sql), liest nur
- Einstellungen kommen aus Umgebungsvariablen (`Abschnitt__Name`), Geheimnisse lokal aus User Secrets:
  `dotnet user-secrets set "Abschnitt:Name" "Wert" --project src/EKeyManager.Backend`

Auslieferung und Betrieb auf dem Server: [deploy/README.md](deploy/README.md)

# I need help
- Im Wiki findest du einige Hilfreiche Seiten
- Ansonsten Frag Jan (Graylay) oder Tobi (tobi-blazor)
