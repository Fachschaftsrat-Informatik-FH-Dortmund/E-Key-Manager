using EKeyManager.Backend.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace EKeyManager.Backend.Datenbank;

/// <summary>
/// Bildet die Tabellen des E-Key-Managers ab, im Bestand mit den Namen aus <c>db.sql</c>.
/// Die Tabellen der Kasse in derselben Datenbank gehören hier nicht hinein, sonst würden
/// Migrationen sie ändern.
/// </summary>
public sealed class EkeyDbContext(DbContextOptions<EkeyDbContext> options) : DbContext(options)
{
    /// <summary>Eigene Tabelle, denn <c>__EFMigrationsHistory</c> gehört der Kasse.</summary>
    public const string Migrationstabelle = "__EkeyMigrationsHistory";

    /// <summary>Höchstens eine offene Ausleihe je E-Key.</summary>
    public const string IndexEineOffeneAusleihe = "ausleihe_eine_offene_je_ekey";

    public DbSet<Ekey> Ekeys => Set<Ekey>();

    public DbSet<Student> Studierende => Set<Student>();

    public DbSet<Ausleihe> Ausleihen => Set<Ausleihe>();

    public DbSet<Vorgang> Vorgaenge => Set<Vorgang>();

    /// <summary>
    /// Liest den E-Key und hält ihn bis zum Ende der Transaktion fest, damit sich gleichzeitige
    /// Vorgänge nicht überholen. Auch das alte Backend wartet darauf, weil es die Zeile ändert.
    /// </summary>
    public async Task<Ekey> EkeyFesthalten(string ekeyId) =>
        (await Ekeys.FromSql($"SELECT * FROM ekey WHERE ekeyid = {ekeyId} FOR UPDATE").ToListAsync()).SingleOrDefault()
        ?? throw new ApiException(404, "ekey_unbekannt", "Diesen E-Key gibt es nicht.");

    // EF legt sonst zu jedem Fremdschlüssel einen Index an, den es im Bestand nicht gibt.
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.Conventions.Remove<ForeignKeyIndexConvention>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ekey>(ekey =>
        {
            ekey.ToTable("ekey", tabelle =>
            {
                tabelle.HasCheckConstraint("ekey_besitzer_check", "besitzer = ANY ('{FSR,Student,verloren}')");
                tabelle.HasCheckConstraint("ekey_zustand_check", "zustand = ANY ('{defekt,gesperrt,funktioniert}')");
                tabelle.HasCheckConstraint("ekey_berechtigung_check", "berechtigung = ANY ('{STUD,FSRF,FSR}')");
            });
            ekey.HasKey(e => e.EkeyId).HasName("ekey_pkey");
            ekey.Property(e => e.EkeyId).HasColumnName("ekeyid");
            ekey.Property(e => e.Besitzer).HasColumnName("besitzer").HasConversion(
                wert => Datenbankwerte.Text(wert), text => Datenbankwerte.Besitzer(text));
            ekey.Property(e => e.Zustand).HasColumnName("zustand").HasConversion(
                wert => Datenbankwerte.Text(wert), text => Datenbankwerte.Zustand(text));
            ekey.Property(e => e.Berechtigung).HasColumnName("berechtigung").HasConversion(
                wert => Datenbankwerte.Text(wert), text => Datenbankwerte.Berechtigung(text));
            ekey.Property(e => e.Notiz).HasColumnName("notiz");
        });

        modelBuilder.Entity<Student>(student =>
        {
            student.ToTable("student");
            student.HasKey(s => s.Matrikelnummer).HasName("student_pkey");
            student.Property(s => s.Matrikelnummer).HasColumnName("matrnr").ValueGeneratedNever();
            student.Property(s => s.Vorname).HasColumnName("vorname");
            student.Property(s => s.Nachname).HasColumnName("nachname");
            student.Property(s => s.Email).HasColumnName("email");
        });

        modelBuilder.Entity<Ausleihe>(ausleihe =>
        {
            ausleihe.ToTable("ausleihe", tabelle => tabelle.HasTrigger("ausleihe"));
            ausleihe.HasKey(a => a.AusleihNr).HasName("ausleihe_pkey");
            ausleihe.Property(a => a.AusleihNr).HasColumnName("ausleihnr").UseIdentityAlwaysColumn();
            ausleihe.Property(a => a.Matrikelnummer).HasColumnName("matrnr");
            ausleihe.Property(a => a.EkeyId).HasColumnName("ekeyid");
            ausleihe.Property(a => a.Beginn).HasColumnName("beginn");
            ausleihe.Property(a => a.Ende).HasColumnName("ende");
            ausleihe.Property(a => a.Notiz).HasColumnName("notiz");
            ausleihe.Property(a => a.LetzteRueckmeldung).HasColumnName("letzte_rückmeldung");
            ausleihe.Property(a => a.HatStudienbescheinigung).HasColumnName("hat_studienbescheinigung");
            ausleihe.Property(a => a.Pfand).HasColumnName("pfand").HasDefaultValue(25);

            ausleihe.HasOne(a => a.Student).WithMany().HasForeignKey(a => a.Matrikelnummer)
                .HasConstraintName("ausleihe_matrnr_fkey").OnDelete(DeleteBehavior.NoAction);
            ausleihe.HasOne(a => a.Ekey).WithMany().HasForeignKey(a => a.EkeyId)
                .HasConstraintName("ausleihe_ekeyid_fkey").OnDelete(DeleteBehavior.NoAction);
            ausleihe.HasIndex(a => new { a.EkeyId, a.Ende }).IsUnique().HasDatabaseName("ausleihe_ekeyid_ende_key");
            ausleihe.HasIndex(a => a.EkeyId, IndexEineOffeneAusleihe).IsUnique().HasFilter("ende IS NULL");
        });

        modelBuilder.Entity<Vorgang>(vorgang =>
        {
            // Ohne Fremdschlüssel: Das Protokoll bleibt, wenn ein E-Key gelöscht wird.
            vorgang.ToTable("vorgang", tabelle => tabelle.HasCheckConstraint("vorgang_art_check",
                $"art IN ({string.Join(", ", Enum.GetValues<VorgangArt>().Select(art => $"'{Datenbankwerte.Text(art)}'"))})"));
            vorgang.HasKey(v => v.VorgangNr).HasName("vorgang_pkey");
            vorgang.Property(v => v.VorgangNr).HasColumnName("vorgangnr").UseIdentityAlwaysColumn();
            vorgang.Property(v => v.Zeit).HasColumnName("zeit").HasDefaultValueSql("now()");
            vorgang.Property(v => v.Art).HasColumnName("art").HasConversion(
                wert => Datenbankwerte.Text(wert), text => Datenbankwerte.VorgangArt(text));
            vorgang.Property(v => v.EkeyId).HasColumnName("ekeyid");
            vorgang.Property(v => v.AusleihNr).HasColumnName("ausleihnr");
            vorgang.Property(v => v.BenutzerId).HasColumnName("benutzer_id");
            vorgang.Property(v => v.BenutzerName).HasColumnName("benutzer_name");
        });
    }
}
