using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EKeyManager.Backend.Datenbank.Migrationen
{
    /// <inheritdoc />
    public partial class VorgangProtokollieren : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "vorgang",
                columns: table => new
                {
                    vorgangnr = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    zeit = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    art = table.Column<string>(type: "text", nullable: false),
                    ekeyid = table.Column<string>(type: "text", nullable: false),
                    ausleihnr = table.Column<int>(type: "integer", nullable: true),
                    benutzer_id = table.Column<string>(type: "text", nullable: false),
                    benutzer_name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("vorgang_pkey", x => x.vorgangnr);
                    table.CheckConstraint("vorgang_art_check", "art IN ('ausleihe', 'rueckgabe', 'sperrung', 'entsperrung', 'gesperrt_zurueckgenommen', 'ekey_angelegt', 'ekey_geaendert', 'ekey_geloescht', 'student_geaendert')");
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "vorgang");
        }
    }
}
