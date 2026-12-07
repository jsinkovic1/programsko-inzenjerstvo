using Npgsql;

namespace CharterBackend.IntegrationTests.Baza;

// Testovi pravila koja provodi sama baza: EXCLUDE, CHECK i okidači.
// Svaki test radi u svojoj transakciji koja se na kraju poništava, pa testovi ne ostavljaju podatke.
// Iznimka je DB-09, koji mora potvrditi transakcije i zato sam briše svoje zapise.
public class BazaTests(PostgresBaza baza) : IClassFixture<PostgresBaza>
{
    // Kodovi pogrešaka PostgreSQL-a
    private const string IskljucenjePrekrseno = "23P01"; // EXCLUDE (preklapanje termina)
    private const string CheckPrekrsen = "23514";        // CHECK ograničenje
    private const string IznimkaIzOkidaca = "P0001";     // RAISE EXCEPTION u okidaču

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Datumi daleko u budućnosti, da se ne sudare s terminima iz seed podataka
    private static DateTime Datum(int dan, int sat = 10) => new(2099, 7, dan, sat, 0, 0, DateTimeKind.Unspecified);

    private static async Task<int> UmetniTermin(NpgsqlConnection veza, int idPlovila, DateTime od, DateTime @do, string status)
    {
        await using var naredba = new NpgsqlCommand(
            "INSERT INTO termin (vrijemeod, vrijemedo, status, idplovila) VALUES (@od, @do, @status, @plovilo) RETURNING idtermina",
            veza);
        naredba.Parameters.AddWithValue("od", od);
        naredba.Parameters.AddWithValue("do", @do);
        naredba.Parameters.AddWithValue("status", status);
        naredba.Parameters.AddWithValue("plovilo", idPlovila);
        return (int)(await naredba.ExecuteScalarAsync(Ct))!;
    }

    private static async Task<object?> Izvrsi(NpgsqlConnection veza, string sql)
    {
        await using var naredba = new NpgsqlCommand(sql, veza);
        return await naredba.ExecuteScalarAsync(Ct);
    }

    [Fact(DisplayName = "DB-01: skripte iz db/ izvode se na svježoj bazi i pune katalog")]
    public async Task DB01_Skripte_IzvodeSeNaSvjezojBazi()
    {
        // Arrange: fixture je već izveo obje skripte; da je ijedna pala, nijedan test u klasi ne bi krenuo
        await using var veza = await baza.OtvoriVezu();

        // Act
        var luke = (long)(await Izvrsi(veza, "SELECT count(*) FROM luka"))!;
        var plovila = (long)(await Izvrsi(veza, "SELECT count(*) FROM plovilo"))!;
        var btreeGist = (long)(await Izvrsi(veza, "SELECT count(*) FROM pg_extension WHERE extname = 'btree_gist'"))!;

        // Assert: broj zapisa nije fiksan, jer se seed proširuje
        Assert.True(luke > 0, "Nema luka u seed podacima");
        Assert.True(plovila > 0, "Nema plovila u seed podacima");
        Assert.Equal(1, btreeGist); // potrebno za EXCLUDE USING gist
    }

    [Theory(DisplayName = "DB-02: preklapajući aktivni termini istog plovila se odbijaju")]
    [InlineData("ZAHTJEV", "ZAHTJEV")]
    [InlineData("POTVRDENA", "ZAHTJEV")]
    [InlineData("NEDOSTUPAN TERMIN", "ZAHTJEV")]   // rezervacija preko servisa
    [InlineData("POTVRDENA", "NEDOSTUPAN TERMIN")] // servis preko rezervacije
    public async Task DB02_PreklapanjeIstogPlovila_Odbijeno(string postojeci, string novi)
    {
        // Arrange
        await using var veza = await baza.OtvoriVezu();
        await using var tx = await veza.BeginTransactionAsync(Ct);
        await UmetniTermin(veza, 1, Datum(1), Datum(4), postojeci);

        // Act + Assert: 3. – 5. 7. preklapa 1. – 4. 7.
        var ex = await Assert.ThrowsAsync<PostgresException>(() => UmetniTermin(veza, 1, Datum(3), Datum(5), novi));
        Assert.Equal(IskljucenjePrekrseno, ex.SqlState);
    }

    [Fact(DisplayName = "DB-03: dodirni termini istog plovila i isti termin drugog plovila su dopušteni")]
    public async Task DB03_DodirniTerminiIDrugoPlovilo_Dopusteno()
    {
        // Arrange
        await using var veza = await baza.OtvoriVezu();
        await using var tx = await veza.BeginTransactionAsync(Ct);
        await UmetniTermin(veza, 1, Datum(1), Datum(4), "POTVRDENA");

        // Act: [od, do) – novi počinje točno kad prethodni završava; drugo plovilo u istom razdoblju
        var dodirni = await UmetniTermin(veza, 1, Datum(4), Datum(6), "ZAHTJEV");
        var drugoPlovilo = await UmetniTermin(veza, 2, Datum(1), Datum(4), "POTVRDENA");

        // Assert: oba upisa su prošla
        Assert.True(dodirni > 0);
        Assert.True(drugoPlovilo > 0);
    }

    [Fact(DisplayName = "DB-04: otkazani termin ne zauzima plovilo")]
    public async Task DB04_OtkazaniTermin_NeBlokira()
    {
        // Arrange
        await using var veza = await baza.OtvoriVezu();
        await using var tx = await veza.BeginTransactionAsync(Ct);
        await UmetniTermin(veza, 1, Datum(1), Datum(4), "OTKAZANA");

        // Act: novi zahtjev preko otkazanog termina
        var novi = await UmetniTermin(veza, 1, Datum(2), Datum(3), "ZAHTJEV");

        // Assert
        Assert.True(novi > 0);
    }

    [Fact(DisplayName = "DB-05: otkazani termin ne može se vratiti u aktivni preko zauzetog razdoblja")]
    public async Task DB05_VracanjeOtkazanogPrekoZauzetog_Odbijeno()
    {
        // Arrange: stari termin otkazan, zatim je netko drugi rezervirao isto razdoblje
        await using var veza = await baza.OtvoriVezu();
        await using var tx = await veza.BeginTransactionAsync(Ct);
        var otkazani = await UmetniTermin(veza, 1, Datum(1), Datum(4), "OTKAZANA");
        await UmetniTermin(veza, 1, Datum(2), Datum(3), "POTVRDENA");

        // Act + Assert: vraćanje starog termina u ZAHTJEV stvorilo bi preklapanje
        var ex = await Assert.ThrowsAsync<PostgresException>(() =>
            Izvrsi(veza, $"UPDATE termin SET status = 'ZAHTJEV' WHERE idtermina = {otkazani}"));
        Assert.Equal(IskljucenjePrekrseno, ex.SqlState);
    }

    [Fact(DisplayName = "DB-06: na rezervaciju se veže najviše jedan klijent, a djelatnika može biti više")]
    public async Task DB06_JedanKlijentPoRezervaciji()
    {
        // Arrange: rezervacija, dva klijenta i jedan skiper
        await using var veza = await baza.OtvoriVezu();
        await using var tx = await veza.BeginTransactionAsync(Ct);
        var termin = await UmetniTermin(veza, 1, Datum(1), Datum(4), "ZAHTJEV");
        await Izvrsi(veza, $"INSERT INTO rezervacija (idtermina, iznos, poslanaobavijest, brojosoba, datumkreiranja) VALUES ({termin}, 3600, false, 4, '2099-06-01')");
        var klijent1 = (int)(await Izvrsi(veza, "INSERT INTO korisnik (googlesubject, ime, prezime, mail, aktivan, uloga) VALUES ('db-k1', 'Ana', 'Test', 'k1@example.com', true, 'KORISNIK') RETURNING idkorisnika"))!;
        var klijent2 = (int)(await Izvrsi(veza, "INSERT INTO korisnik (googlesubject, ime, prezime, mail, aktivan, uloga) VALUES ('db-k2', 'Ivo', 'Test', 'k2@example.com', true, 'KORISNIK') RETURNING idkorisnika"))!;
        var skiper = (int)(await Izvrsi(veza, "INSERT INTO korisnik (googlesubject, ime, prezime, mail, aktivan, uloga) VALUES ('db-s1', 'Pero', 'Test', 's1@example.com', true, 'SKIPER') RETURNING idkorisnika"))!;

        // Act: prvi klijent i skiper prolaze
        await Izvrsi(veza, $"INSERT INTO korisnik_rezervacija (idtermina, idkorisnika) VALUES ({termin}, {klijent1})");
        await Izvrsi(veza, $"INSERT INTO korisnik_rezervacija (idtermina, idkorisnika) VALUES ({termin}, {skiper})");

        // Assert: drugi klijent se odbija u okidaču
        var ex = await Assert.ThrowsAsync<PostgresException>(() =>
            Izvrsi(veza, $"INSERT INTO korisnik_rezervacija (idtermina, idkorisnika) VALUES ({termin}, {klijent2})"));
        Assert.Equal(IznimkaIzOkidaca, ex.SqlState);
    }

    [Fact(DisplayName = "DB-07: rezervacija se ne može vezati na termin nedostupnosti")]
    public async Task DB07_RezervacijaNadNedostupnimTerminom_Odbijena()
    {
        // Arrange
        await using var veza = await baza.OtvoriVezu();
        await using var tx = await veza.BeginTransactionAsync(Ct);
        var termin = await UmetniTermin(veza, 1, Datum(1), Datum(4), "NEDOSTUPAN TERMIN");

        // Act + Assert (status mora odgovarati podtipu)
        var ex = await Assert.ThrowsAsync<PostgresException>(() =>
            Izvrsi(veza, $"INSERT INTO rezervacija (idtermina, iznos, poslanaobavijest, brojosoba, datumkreiranja) VALUES ({termin}, 3600, false, 4, '2099-06-01')"));
        Assert.Equal(IznimkaIzOkidaca, ex.SqlState);
    }

    [Theory(DisplayName = "DB-08: termin u kojem povrat nije nakon preuzimanja se odbija")]
    [InlineData(4, 4)] // povrat = preuzimanje
    [InlineData(4, 3)] // povrat prije preuzimanja
    public async Task DB08_NeispravnoRazdoblje_Odbijeno(int odDan, int doDan)
    {
        // Arrange
        await using var veza = await baza.OtvoriVezu();
        await using var tx = await veza.BeginTransactionAsync(Ct);

        // Act + Assert (CHECK ispravan_termin)
        var ex = await Assert.ThrowsAsync<PostgresException>(() =>
            UmetniTermin(veza, 1, Datum(odDan), Datum(doDan), "ZAHTJEV"));
        Assert.Equal(CheckPrekrsen, ex.SqlState);
    }

    [Fact(DisplayName = "DB-09: od dva istodobna zahtjeva za isti termin prolazi točno jedan")]
    public async Task DB09_IstodobniZahtjevi_ProlaziTocnoJedan()
    {
        // Arrange: dvije neovisne veze, kao dva korisnika koja u isti trenutak šalju zahtjev
        const int plovilo = 3;
        using var start = new Barrier(2);

        async Task<bool> PokusajRezervirati()
        {
            await using var veza = await baza.OtvoriVezu();
            await using var tx = await veza.BeginTransactionAsync(Ct);
            // oba zahtjeva krenu istovremeno; vremensko ograničenje da test ne visi ako druga veza ne uspije
            Assert.True(start.SignalAndWait(TimeSpan.FromSeconds(30), Ct), "Druga veza nije krenula");
            try
            {
                await UmetniTermin(veza, plovilo, Datum(10), Datum(14), "ZAHTJEV");
                await tx.CommitAsync(Ct);
                return true;
            }
            catch (PostgresException ex) when (ex.SqlState == IskljucenjePrekrseno)
            {
                return false;
            }
        }

        try
        {
            // Act
            var rezultati = await Task.WhenAll(Task.Run(PokusajRezervirati, Ct), Task.Run(PokusajRezervirati, Ct));

            // Assert: točno jedan uspjeh, drugi je odbijen preklapanjem
            Assert.Equal(1, rezultati.Count(uspjeh => uspjeh));
        }
        finally
        {
            // Ovaj test potvrđuje transakciju, pa sam briše svoj termin
            await using var veza = await baza.OtvoriVezu();
            await Izvrsi(veza, $"DELETE FROM termin WHERE idplovila = {plovilo} AND vrijemeod = '2099-07-10 10:00'");
        }
    }
}
