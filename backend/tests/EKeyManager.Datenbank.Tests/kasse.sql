-- Nachbau der Kassentabellen, nur für Tests. Spalten, Typen und NOT NULL stammen aus der
-- Tabellendefinition vom 15.01.2026. Die Fremdschlüssel auf weitere Kassentabellen fehlen,
-- weil db.sql die betroffenen Spalten nicht beschreibt.
CREATE TABLE "Einnahmen" (
    "Id" text PRIMARY KEY,
    "EinnahmeKategorie" integer NOT NULL,
    "Titel" text NOT NULL,
    "Betrag" numeric NOT NULL,
    "Konto" integer NOT NULL,
    "Notizen" text,
    "ErstellDatum" timestamptz NOT NULL,
    "AusführDatum" timestamptz,
    "EinzahlName" text NOT NULL DEFAULT '',
    "isAusgedruckt" boolean NOT NULL DEFAULT false,
    "BelegNr" text,
    "LegislaturperiodeId" text,
    "ErstelltVonId" text
);

CREATE TABLE "Ausgaben" (
    "Id" text PRIMARY KEY,
    "AusgabenKategorie" integer NOT NULL,
    "Titel" text NOT NULL,
    "Betrag" numeric NOT NULL,
    "Konto" integer NOT NULL,
    "Notizen" text,
    "ErstellDatum" timestamptz NOT NULL,
    "AusführDatum" timestamptz,
    "EmpfängerName" text NOT NULL DEFAULT '',
    "Bezahlmethode" integer NOT NULL,
    "EmpfängerIban" text,
    "BeschlussDatum" timestamptz,
    "Trinkgeld" numeric NOT NULL DEFAULT 0.0,
    "isAusgedruckt" boolean NOT NULL DEFAULT false,
    "BeschlussId" integer,
    "BelegNr" text,
    "LegislaturperiodeId" text,
    "Referenznummer" text,
    "ErstelltVonId" text
);

-- db.sql vergibt am Ende Rechte an diese Rolle.
CREATE ROLE ekey_manager NOLOGIN;
