# EKeyManager

Mockup: [E-Key-ManagerV1.2.pdf](https://github.com/tobi-blazor/E-Key-Manager/files/14649310/E-Key-ManagerV1.2.pdf)

in angular frontent:
- npm install
- ng serve

restapi backend
- npm install
- node server.js

vertragseite
- npm install
- node app.js

backend (neu, ASP.NET Core auf .NET 10)
- ersetzt schrittweise `restapi`, siehe [Umbauplan](docs/umbauplan.md). Bisher Anmeldung, Bestand, Ausleihe, Rückgabe, Sperrung und Vertragsdruck
- Voraussetzung: [.NET-10-SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- cd backend
- dotnet run --project src/EKeyManager.Backend
- Prüfen: http://localhost:5080/health
- Tests: dotnet test (die Datenbanktests brauchen laufendes Docker)
- Vertrag mit der Oberfläche: [openapi.json](backend/openapi.json). `OpenApiTests` prüft, dass er zum Code passt, und schreibt ihn mit `OPENAPI_SCHREIBEN=1` neu
- Datenbank: `ConnectionStrings__Ekey` als Umgebungsvariable oder User Secret `ConnectionStrings:Ekey`. Ohne sie startet der Dienst, `/health` antwortet, `/health/datenbank` meldet 503
- Migrationen laufen nie beim Start, sondern nur bewusst: `dotnet run --project src/EKeyManager.Backend -- migrieren` (auf dem Server `dotnet EKeyManager.Backend.dll migrieren`). Voraussetzung ist eine Datenbank aus `db.sql`. Vor der Produktivdatenbank: Backup, Schema mit `db.sql` abgleichen, Konsistenzprüfung
- Auf dem Server nutzt der Dienst die Rolle `ekey_dienst` mit wenigen Rechten: [deploy/datenbankrolle.sql](deploy/datenbankrolle.sql). Nach Migrationen mit neuen Tabellen dort ergänzen und erneut ausführen. Die API-Tests laufen mit dieser Rolle
- Neue Migration: `dotnet tool restore`, dann `dotnet ef migrations add <Name> --project src/EKeyManager.Backend -o Datenbank/Migrationen`
- Widersprüche im Datenbestand suchen: [konsistenzpruefung.sql](backend/sql/konsistenzpruefung.sql), liest nur
- Anmeldung: Access-Token von Authentik, Einrichtung in [deploy/authentik.md](deploy/authentik.md). Jede Route außer `/health` und `/health/datenbank` verlangt eine der beiden Gruppen, das prüft `RoutenrechteTests`
- Einstellungen kommen aus Umgebungsvariablen (`Abschnitt__Name`), Geheimnisse lokal aus User Secrets:
  `dotnet user-secrets set "Abschnitt:Name" "Wert" --project src/EKeyManager.Backend`

Die Karma-Tests in angular-frontend (`ng test`) scheitern derzeit alle und laufen deshalb nicht in der CI. Etappe 2 des Umbauplans ersetzt sie.

# I need help
- Im Wiki findest du einige Hilfreiche Seiten
- Ansonsten Frag Jan (Graylay) oder Tobi (tobi-blazor)
