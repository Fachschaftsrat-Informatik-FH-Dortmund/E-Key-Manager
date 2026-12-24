# EKeyManager

Mockup: [E-Key-ManagerV1.2.pdf](https://github.com/tobi-blazor/E-Key-Manager/files/14649310/E-Key-ManagerV1.2.pdf)

in angular frontent:
- npm install
- npm start
- Tests: npm test (braucht Chrome)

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

Die Frontend-Tests laufen noch nicht in der CI, das folgt mit dem nächsten Paket aus Etappe 2.

# I need help
- Im Wiki findest du einige Hilfreiche Seiten
- Ansonsten Frag Jan (Graylay) oder Tobi (tobi-blazor)
