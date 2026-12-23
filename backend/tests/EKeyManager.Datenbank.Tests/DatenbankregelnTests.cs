namespace EKeyManager.Datenbank.Tests;

/// <summary>Was die Datenbank heute schon selbst ablehnt.</summary>
public class DatenbankregelnTests(PostgresServer server)
{
    private const string NotNull = "23502", Fremdschluessel = "23503", Eindeutig = "23505", Pruefregel = "23514",
        ZahlZuGross = "22003", Ausnahme = "P0001";

    [Theory]
    [InlineData("INSERT INTO ekey VALUES ('X', 'niemand', 'funktioniert', 'STUD')", Pruefregel)]
    [InlineData("INSERT INTO ekey VALUES ('X', 'FSR', 'kaputt', 'STUD')", Pruefregel)]
    [InlineData("INSERT INTO ekey VALUES ('X', 'FSR', 'funktioniert', 'ALLE')", Pruefregel)]
    [InlineData("INSERT INTO ekey VALUES ('X', 'fsr', 'funktioniert', 'STUD')", Pruefregel)]
    [InlineData("INSERT INTO ekey VALUES (NULL, 'FSR', 'funktioniert', 'STUD')", NotNull)]
    [InlineData("INSERT INTO ekey VALUES ('TESTKEY1', 'FSR', 'funktioniert', 'STUD')", Eindeutig)]
    [InlineData("INSERT INTO student VALUES (1000001, 'A', 'B', 'c@example.org')", Eindeutig)]
    [InlineData("INSERT INTO student VALUES (1000003, NULL, 'B', 'c@example.org')", NotNull)]
    [InlineData("INSERT INTO student VALUES (2147483648, 'A', 'B', 'c@example.org')", ZahlZuGross)]
    [InlineData("INSERT INTO ausleihe (matrnr, ekeyid, beginn) VALUES (9999999, 'TESTKEY1', now())", Fremdschluessel)]
    [InlineData("INSERT INTO ausleihe (matrnr, ekeyid, beginn) VALUES (1000001, 'FEHLT', now())", Fremdschluessel)]
    [InlineData("INSERT INTO ausleihe (matrnr, ekeyid, beginn) VALUES (1000001, 'TESTKEY1', NULL)", NotNull)]
    // Der Buchungstitel enthält die Matrikelnummer und wird ohne sie NULL.
    [InlineData("INSERT INTO ausleihe (matrnr, ekeyid, beginn) VALUES (NULL, 'TESTKEY1', now())", NotNull)]
    [InlineData("SELECT keyzurueck('FEHLT')", Ausnahme)]
    [InlineData("SELECT keyzurueck('TESTKEY1')", Ausnahme)]
    [InlineData("SELECT keyentsperren('FEHLT', NULL)", Ausnahme)]
    [InlineData("SELECT keyentsperren('TESTKEY1', NULL)", Ausnahme)]
    public async Task Ungueltiges_wird_abgelehnt_und_hinterlaesst_nichts(string sql, string sqlState)
    {
        var db = await (await server.NeueDatenbank()).MitKey();

        await TestDatenbank.AbgelehntMit(sqlState, () => db.Sql(sql));

        Assert.Equal("FSR|funktioniert", await db.KeyStand());
        Assert.Empty(await db.Zeilen("SELECT 1 FROM ausleihe"));
        Assert.Empty(await db.Einnahmen());
    }

    [Theory]
    [InlineData("DELETE FROM ekey")]
    [InlineData("DELETE FROM student WHERE matrnr = 1000001")]
    public async Task Verlauf_schuetzt_Key_und_Student_vor_dem_Loeschen(string sql)
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();
        await db.Zurueckgeben();

        await TestDatenbank.AbgelehntMit(Fremdschluessel, () => db.Sql(sql));
    }

    [Fact]
    public async Task Gesperrter_Key_beim_Studenten_laesst_sich_nicht_entsperren()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();
        await db.Sperren();

        await TestDatenbank.AbgelehntMit(Ausnahme, () => db.Entsperren());

        Assert.Equal("Student|gesperrt", await db.KeyStand());
    }

    [Theory]
    [InlineData("Student")]
    [InlineData("verloren")]
    public async Task Sperrung_ohne_offene_Ausleihe_scheitert_ohne_Buchung(string besitzer)
    {
        var db = await (await server.NeueDatenbank()).MitKey(besitzer);

        await TestDatenbank.AbgelehntMit(NotNull, () => db.Sperren());

        Assert.Empty(await db.Ausgaben());
        Assert.Equal($"{besitzer}|funktioniert", await db.KeyStand());
    }

    [Fact]
    public async Task Zweite_Sperrung_scheitert_und_bucht_nicht_erneut()
    {
        var db = await (await server.NeueDatenbank()).MitKey();
        await db.Ausleihen();
        await db.Sperren();

        await TestDatenbank.AbgelehntMit(NotNull, () => db.Sperren());

        Assert.Single(await db.Ausgaben());
    }
}
