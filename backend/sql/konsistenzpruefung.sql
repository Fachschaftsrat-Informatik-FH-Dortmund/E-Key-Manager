-- Sucht widersprüchliche Daten zwischen E-Keys, Ausleihen und Kassenbuchungen.
-- Liest nur. Keine Zeile heißt: nichts gefunden. Die Ausgabe nennt nur Ausleihnummern,
-- E-Key-IDs und Buchungs-IDs, keine Matrikelnummern oder Namen.
--
-- Treffer sind Hinweise zum Nachsehen, keine Beweise: Ausleihen aus der Zeit vor der
-- Kassenanbindung haben zum Beispiel zu Recht keine Buchung.

SELECT 'mehrere_offene_ausleihen' AS pruefung, ekeyid AS kennung
FROM ausleihe WHERE ende IS NULL AND ekeyid IS NOT NULL GROUP BY ekeyid HAVING count(*) > 1

UNION ALL
SELECT 'verliehen_aber_beim_fsr', a.ausleihnr::text
FROM ausleihe a JOIN ekey k USING (ekeyid) WHERE a.ende IS NULL AND k.besitzer = 'FSR'

UNION ALL
SELECT 'verliehen_aber_gesperrt', a.ausleihnr::text
FROM ausleihe a JOIN ekey k USING (ekeyid) WHERE a.ende IS NULL AND k.zustand = 'gesperrt'

UNION ALL
-- Gesperrte Keys dürfen ohne offene Ausleihe beim Studenten liegen, bis er sie abgibt.
SELECT 'beim_studenten_ohne_ausleihe', k.ekeyid
FROM ekey k
WHERE k.besitzer = 'Student' AND k.zustand <> 'gesperrt'
  AND NOT EXISTS (SELECT 1 FROM ausleihe a WHERE a.ekeyid = k.ekeyid AND a.ende IS NULL)

UNION ALL
SELECT 'ende_vor_beginn', ausleihnr::text FROM ausleihe WHERE ende < beginn

UNION ALL
SELECT 'ausleihe_ohne_key_oder_student', ausleihnr::text FROM ausleihe WHERE ekeyid IS NULL OR matrnr IS NULL

UNION ALL
SELECT 'einnahme_fehlt', a.ausleihnr::text
FROM ausleihe a WHERE NOT EXISTS (SELECT 1 FROM "Einnahmen" e WHERE e."Id" = 'E-Ekey-' || a.ausleihnr)

UNION ALL
SELECT 'einnahme_weicht_vom_pfand_ab', a.ausleihnr::text
FROM ausleihe a JOIN "Einnahmen" e ON e."Id" = 'E-Ekey-' || a.ausleihnr WHERE e."Betrag" IS DISTINCT FROM a.pfand

UNION ALL
SELECT 'ausgabe_fehlt', a.ausleihnr::text
FROM ausleihe a
WHERE a.ende IS NOT NULL AND NOT EXISTS (SELECT 1 FROM "Ausgaben" g WHERE g."Id" = 'A-Ekey-' || a.ausleihnr)

UNION ALL
SELECT 'ausgabe_trotz_offener_ausleihe', a.ausleihnr::text
FROM ausleihe a JOIN "Ausgaben" g ON g."Id" = 'A-Ekey-' || a.ausleihnr WHERE a.ende IS NULL

UNION ALL
-- Erlaubt sind das volle Pfand (Rückgabe) und 0 (Sperrung).
SELECT 'ausgabe_weicht_vom_pfand_ab', a.ausleihnr::text
FROM ausleihe a JOIN "Ausgaben" g ON g."Id" = 'A-Ekey-' || a.ausleihnr
WHERE g."Betrag" <> 0 AND g."Betrag" IS DISTINCT FROM a.pfand

UNION ALL
SELECT 'buchung_ohne_ausleihe', b.id
FROM (SELECT "Id" AS id FROM "Einnahmen" WHERE "Id" LIKE 'E-Ekey-%'
      UNION ALL SELECT "Id" FROM "Ausgaben" WHERE "Id" LIKE 'A-Ekey-%') b
WHERE NOT EXISTS (SELECT 1 FROM ausleihe a WHERE substr(b.id, 8) = a.ausleihnr::text)

ORDER BY 1, 2;
