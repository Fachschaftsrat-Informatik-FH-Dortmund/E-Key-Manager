using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace EKeyManager.Backend.Datenbank;

/// <summary>
/// Bildet die drei Tabellen des E-Key-Managers ab, mit den Namen aus <c>db.sql</c>.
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
    }
}
