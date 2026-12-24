using EKeyManager.Backend.Datenbank;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace EKeyManager.Datenbank.Tests;

public class ModellTests(PostgresServer server)
{
    private static CancellationToken Abbruch => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Jeder_erlaubte_Wert_laesst_sich_schreiben_und_lesen()
    {
        var db = await server.Migriert.NeueDatenbank();
        var alle = (from besitzer in Enum.GetValues<Besitzer>()
                    from zustand in Enum.GetValues<Zustand>()
                    from berechtigung in Enum.GetValues<Berechtigung>()
                    select (besitzer, zustand, berechtigung)).ToList();
        await using (var schreiben = db.Kontext())
        {
            schreiben.Ekeys.AddRange(alle.Select((wert, i) => new Ekey
            {
                EkeyId = $"K{i:00}",
                Besitzer = wert.besitzer,
                Zustand = wert.zustand,
                Berechtigung = wert.berechtigung,
            }));
            await schreiben.SaveChangesAsync(Abbruch);
        }

        await using var lesen = db.Kontext();
        var gelesen = await lesen.Ekeys.OrderBy(e => e.EkeyId).ToListAsync(Abbruch);

        Assert.Equal(alle, gelesen.Select(e => (e.Besitzer, e.Zustand, e.Berechtigung)));
    }

    [Fact]
    public async Task Ausleihe_ueber_EF_loest_die_Pfandbuchung_aus()
    {
        var db = await (await server.Migriert.NeueDatenbank()).MitKey();
        await using var kontext = db.Kontext();
        var ausleihe = NeueAusleihe();

        kontext.Ausleihen.Add(ausleihe);
        await kontext.SaveChangesAsync(Abbruch);

        Assert.Equal(1, ausleihe.AusleihNr);
        Assert.Equal(25, ausleihe.Pfand);
        Assert.Equal(["E-Ekey-1|4|25|1000001"], await db.Einnahmen());
        Assert.Equal("Student|funktioniert", await db.KeyStand());
    }

    [Fact]
    public async Task Zweite_offene_Ausleihe_ist_am_Namen_des_Index_erkennbar()
    {
        var db = await (await server.Migriert.NeueDatenbank()).MitKey();
        await db.Ausleihen();
        await using var kontext = db.Kontext();
        kontext.Ausleihen.Add(NeueAusleihe());

        var fehler = await Assert.ThrowsAsync<DbUpdateException>(() => kontext.SaveChangesAsync(Abbruch));

        Assert.Equal(EkeyDbContext.IndexEineOffeneAusleihe,
            Assert.IsType<PostgresException>(fehler.InnerException).ConstraintName);
    }

    [Fact]
    public async Task Datenbankfehler_schreiben_keine_Personendaten_ins_Protokoll()
    {
        var db = await (await server.Migriert.NeueDatenbank()).MitKey();
        var protokoll = new List<string>();
        await using var kontext = new EkeyDbContext(new DbContextOptionsBuilder<EkeyDbContext>()
            .UseNpgsql(db.Verbindungszeichenfolge).LogTo(protokoll.Add, LogLevel.Debug).Options);
        kontext.Studierende.Add(new Student
        {
            Matrikelnummer = TestDatenbank.Student,
            Vorname = "Vorname-Geheim",
            Nachname = "Nachname-Geheim",
            Email = "geheim@example.org",
        });

        await Assert.ThrowsAsync<DbUpdateException>(() => kontext.SaveChangesAsync(Abbruch));

        var alles = string.Join('\n', protokoll);
        Assert.Contains("student_pkey", alles);
        Assert.DoesNotContain("geheim", alles, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(TestDatenbank.Student.ToString(), alles);
    }

    private static Ausleihe NeueAusleihe() => new()
    {
        Matrikelnummer = TestDatenbank.Student,
        EkeyId = TestDatenbank.Key,
        Beginn = DateTimeOffset.UtcNow,
    };
}
