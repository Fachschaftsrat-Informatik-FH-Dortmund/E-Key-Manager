-- Eigene Datenbankrolle für den Dienst, siehe docs/sicherheitskonzept.md. Beliebig oft ausführbar.
--
-- Vorher: Migrationen anwenden (`migrieren`, mit der Eigentümer-Rolle).
-- Ausführen:  sudo -u postgres psql -v ON_ERROR_STOP=1 -1 -d <Datenbank> -f datenbankrolle.sql
-- Danach einmalig ein neues Passwort setzen, das psql verdeckt abfragt:
--             sudo -u postgres psql -c '\password ekey_dienst'
-- Prüfen, erwartet wird "permission denied":
--             sudo -u postgres psql -d <Datenbank> -c 'SET ROLE ekey_dienst; UPDATE "Ausgaben" SET "Betrag" = "Betrag" WHERE false'

DO $$
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'ekey_dienst') THEN
        CREATE ROLE ekey_dienst;
    END IF;
END $$;
ALTER ROLE ekey_dienst LOGIN NOSUPERUSER NOCREATEDB NOCREATEROLE;

REVOKE ALL ON ALL TABLES IN SCHEMA public FROM ekey_dienst;
REVOKE ALL ON SCHEMA public FROM ekey_dienst;

GRANT USAGE ON SCHEMA public TO ekey_dienst;
GRANT SELECT, INSERT, UPDATE, DELETE ON ekey TO ekey_dienst;
GRANT SELECT, INSERT, UPDATE ON student, ausleihe TO ekey_dienst;
GRANT SELECT, INSERT ON vorgang TO ekey_dienst;
-- Trigger und Funktionen buchen mit den Rechten des Aufrufers.
GRANT INSERT ON "Einnahmen", "Ausgaben" TO ekey_dienst;

DO $$
BEGIN
    IF has_schema_privilege('ekey_dienst', 'public', 'CREATE') THEN
        RAISE WARNING 'ekey_dienst darf Tabellen anlegen, weil jeder Nutzer das darf. Mit der Kasse abstimmen, dann: REVOKE CREATE ON SCHEMA public FROM PUBLIC;';
    END IF;
END $$;
