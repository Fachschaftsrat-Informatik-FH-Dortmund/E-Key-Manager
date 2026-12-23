-- Nachbau der Kassentabellen, nur für Tests. Er enthält genau die Spalten, die db.sql
-- beschreibt. Typen und NOT NULL sind Annahmen, bis das Schema der Produktivdatenbank
-- vorliegt (Umbauplan, Abschnitt 7).
CREATE TABLE "Einnahmen" (
    "Id" text PRIMARY KEY,
    "EinnahmeKategorie" integer NOT NULL,
    "Titel" text,
    "Betrag" numeric NOT NULL,
    "Konto" integer NOT NULL,
    "Notizen" text,
    "ErstellDatum" timestamptz NOT NULL,
    "AusführDatum" timestamptz,
    "EinzahlName" text
);

CREATE TABLE "Ausgaben" (
    "Id" text PRIMARY KEY,
    "AusgabenKategorie" integer NOT NULL,
    "Titel" text,
    "Betrag" numeric NOT NULL,
    "Konto" integer NOT NULL,
    "Notizen" text,
    "ErstellDatum" timestamptz NOT NULL,
    "AusführDatum" timestamptz,
    "EmpfängerName" text,
    "Bezahlmethode" integer NOT NULL
);

-- db.sql vergibt am Ende Rechte an diese Rolle.
CREATE ROLE ekey_manager NOLOGIN;
