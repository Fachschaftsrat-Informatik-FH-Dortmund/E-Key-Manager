using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EKeyManager.Backend.Datenbank.Migrationen
{
    /// <summary>
    /// Verhindert, dass ein E-Key zweimal gleichzeitig verliehen ist. Bestehende Dubletten muss
    /// ein Mensch klären, weil Pfand daran hängt. Die Migration bricht dann ab und ändert nichts.
    /// </summary>
    public partial class EineOffeneAusleiheJeEkey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Die Sperre verhindert, dass zwischen Prüfung und Index eine Ausleihe dazukommt.
            migrationBuilder.Sql(
                """
                LOCK TABLE ausleihe IN SHARE MODE;
                DO $$
                DECLARE
                    dubletten text;
                BEGIN
                    SELECT string_agg(ekeyid, ', ' ORDER BY ekeyid) INTO dubletten
                    FROM (SELECT ekeyid FROM ausleihe
                          WHERE ende IS NULL AND ekeyid IS NOT NULL
                          GROUP BY ekeyid HAVING count(*) > 1) AS mehrfach;
                    IF dubletten IS NOT NULL THEN
                        RAISE EXCEPTION 'Diese E-Keys haben mehrere offene Ausleihen: %. Bitte zuerst klären, welche Ausleihe gilt. Es wurde nichts geändert.', dubletten;
                    END IF;
                END $$;
                """);

            migrationBuilder.CreateIndex(
                name: "ausleihe_eine_offene_je_ekey",
                table: "ausleihe",
                column: "ekeyid",
                unique: true,
                filter: "ende IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.DropIndex(
                name: "ausleihe_eine_offene_je_ekey",
                table: "ausleihe");
    }
}
