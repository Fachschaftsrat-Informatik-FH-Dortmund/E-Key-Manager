namespace EKeyManager.Datenbank.Tests;

/// <summary>Beschreibt ein Datenbankschema als Textzeilen, damit sich zwei Stände vergleichen lassen.</summary>
internal static class Schema
{
    public const string Index = "index|CREATE UNIQUE INDEX ausleihe_eine_offene_je_ekey ON public.ausleihe USING btree (ekeyid) WHERE (ende IS NULL)";

    private const string Tabellenteile = """
        SELECT 'spalte', table_name || '.' || column_name || ' ' || data_type || ' null=' || is_nullable
               || ' default=' || coalesce(column_default, '-') || ' identity=' || coalesce(identity_generation, '-')
        FROM information_schema.columns WHERE table_schema = 'public' AND table_name <> '__EkeyMigrationsHistory'
        UNION ALL
        SELECT 'regel', conrelid::regclass || ' ' || conname || ' ' || pg_get_constraintdef(oid)
        FROM pg_constraint WHERE connamespace = 'public'::regnamespace
             AND conrelid::regclass::text <> '"__EkeyMigrationsHistory"' {0}
        UNION ALL
        SELECT 'index', indexdef FROM pg_indexes WHERE schemaname = 'public' AND tablename <> '__EkeyMigrationsHistory'
        """;

    /// <summary>Alles, auch Trigger, Funktionen und Kassentabellen.</summary>
    public static Task<string[]> Vollstaendig(TestDatenbank db) => db.Zeilen(string.Format(Tabellenteile, "") + """

        UNION ALL
        SELECT 'trigger', pg_get_triggerdef(oid) FROM pg_trigger WHERE NOT tgisinternal
        UNION ALL
        SELECT 'funktion', pg_get_functiondef(oid) FROM pg_proc WHERE pronamespace = 'public'::regnamespace
        ORDER BY 1, 2
        """);

    /// <summary>
    /// Nur die drei Tabellen des E-Key-Managers. Eindeutigkeitsregeln fehlen, weil EF sie als
    /// Index anlegt. Der Index selbst wird verglichen.
    /// </summary>
    public static async Task<string[]> Ekey(TestDatenbank db) =>
        [.. (await db.Zeilen(string.Format(Tabellenteile, "AND contype <> 'u'") + " ORDER BY 1, 2"))
            .Where(zeile => !zeile.Contains("Einnahmen") && !zeile.Contains("Ausgaben"))];

    public static Task<string[]> Daten(TestDatenbank db) => db.Zeilen("""
        SELECT 'ekey', t::text FROM ekey t UNION ALL SELECT 'student', t::text FROM student t
        UNION ALL SELECT 'ausleihe', t::text FROM ausleihe t
        UNION ALL SELECT 'einnahme', t::text FROM "Einnahmen" t UNION ALL SELECT 'ausgabe', t::text FROM "Ausgaben" t
        ORDER BY 1, 2
        """);
}
