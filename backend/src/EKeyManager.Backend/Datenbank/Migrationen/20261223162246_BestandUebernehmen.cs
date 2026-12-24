using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EKeyManager.Backend.Datenbank.Migrationen
{
    /// <summary>
    /// Übernimmt das Schema aus <c>db.sql</c> als Ausgangsstand. Sie ändert nichts, sondern
    /// bricht nur ab, wenn der Bestand fehlt, etwa bei der falschen Datenbank.
    /// </summary>
    public partial class BestandUebernehmen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF to_regclass('ekey') IS NULL OR to_regclass('student') IS NULL OR to_regclass('ausleihe') IS NULL THEN
                        RAISE EXCEPTION 'Die Tabellen ekey, student und ausleihe fehlen. Ist das die richtige Datenbank? Eine neue Datenbank zuerst mit db.sql anlegen.';
                    END IF;
                END $$;
                """);

        /// <summary>Bewusst leer: Der Bestand stammt nicht aus dieser Migration und darf nicht gelöscht werden.</summary>
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
