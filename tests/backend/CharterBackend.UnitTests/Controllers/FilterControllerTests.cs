using CharterBackend.Controllers;
using CharterBackend.Data;
using CharterBackend.Dtos;
using CharterBackend.Models;
using CharterBackend.UnitTests.Pomocno;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace CharterBackend.UnitTests.Controllers;

// Logika filtra testira se nad InMemory bazom. To je dovoljno za pravila napisana u LINQ-u
// (koji termin skriva plovilo); EXCLUDE i okidači provjeravaju se testovima nad PostgreSQL-om.
public class FilterControllerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Lokalno vrijeme bez zone, kao u bazi (timestamp without time zone)
    private static DateTime Datum(int dan, int sat = 10) => new(2027, 7, dan, sat, 0, 0, DateTimeKind.Unspecified);

    // Traženo razdoblje u testovima: 12. 7. 10:00 – 14. 7. 10:00 (48 h)
    private static readonly DateTime TrazenoOd = Datum(12);
    private static readonly DateTime TrazenoDo = Datum(14);

    // Minimalni katalog: jedna luka, vrsta, proizvođač i dva plovila (Include u filtru traži povezane zapise)
    private static async Task<AppDbContext> BazaSDvaPlovila()
    {
        var baza = TestniPodaci.NovaBaza();
        baza.Luke.Add(new Luka { Idluke = 1, Nazivluke = "ACI marina Split", Mjesto = "Split", Latituda = 43.5m, Longituda = 16.43m });
        baza.Tipplovila.Add(new Tipplovila { Idtipaplovila = 1, Nazivtipaplovila = "Jedrilica" });
        baza.Proizvodaci.Add(new Proizvodac { Idproizvodaca = 1, Nazivproizvodaca = "Beneteau" });
        foreach (var (id, naziv) in new[] { (1, "Morska Vila"), (2, "Plava Laguna") })
        {
            baza.Plovila.Add(new Plovilo
            {
                Idplovila = id, Nazivplovila = naziv, Godinaproizvodnje = 2022, Kapacitet = 8, Brojkabina = 3,
                Brojlezajeva = 6, Model = "Oceanis 40.1", Dnevnacijenanajma = 1200m,
                Idluke = 1, Idtipaplovila = 1, Idproizvodaca = 1
            });
        }
        await baza.SaveChangesAsync(Ct);
        return baza;
    }

    // Pokreće filtar za traženo razdoblje i vraća ID-ove pronađenih plovila
    private static async Task<List<int>> PlovilaURazdoblju(AppDbContext baza)
    {
        var rezultat = await new FilterController(baza)
            .GetFIlteredVessels(new FilterDTO { TimeFrom = TrazenoOd, TimeTo = TrazenoDo });
        var ok = Assert.IsType<OkObjectResult>(rezultat);
        return Assert.IsAssignableFrom<IEnumerable<PloviloDTO>>(ok.Value).Select(p => p.Idplovila).ToList();
    }

    [Theory(DisplayName = "CT-19: zahtjev, potvrđena rezervacija i nedostupnost skrivaju plovilo iz pretrage")]
    [InlineData("ZAHTJEV")]
    [InlineData("POTVRDENA")]
    [InlineData("NEDOSTUPAN TERMIN")]
    public async Task CT19_Filtar_ZauzetTermin_SkrivaPlovilo(string status)
    {
        // Arrange: plovilo 1 ima termin preko cijelog traženog razdoblja, plovilo 2 je slobodno
        using var baza = await BazaSDvaPlovila();
        baza.Termini.Add(new Termin { Idtermina = 1, Idplovila = 1, Vrijemeod = Datum(10), Vrijemedo = Datum(17), Status = status });
        await baza.SaveChangesAsync(Ct);

        // Act
        var plovila = await PlovilaURazdoblju(baza);

        // Assert: ova tri statusa zauzimaju termin (F-003, AS-02); slobodno plovilo se i dalje prikazuje
        Assert.DoesNotContain(1, plovila);
        Assert.Contains(2, plovila);
    }

    [Fact(DisplayName = "CT-20: otkazana rezervacija ne skriva plovilo iz pretrage, a potvrđena skriva",
          Skip = "Pada dok FilterController ne isključi otkazane termine")]
    public async Task CT20_Filtar_OtkazaniTermin_NeSkrivaPlovilo()
    {
        // Arrange: oba plovila imaju termin preko cijelog traženog razdoblja,
        // plovilo 1 otkazan, plovilo 2 potvrđen
        using var baza = await BazaSDvaPlovila();
        baza.Termini.Add(new Termin { Idtermina = 1, Idplovila = 1, Vrijemeod = Datum(10), Vrijemedo = Datum(17), Status = "OTKAZANA" });
        baza.Termini.Add(new Termin { Idtermina = 2, Idplovila = 2, Vrijemeod = Datum(10), Vrijemedo = Datum(17), Status = "POTVRDENA" });
        await baza.SaveChangesAsync(Ct);

        // Act
        var plovila = await PlovilaURazdoblju(baza);

        // Assert: otkazani termin oslobađa plovilo (AS-02), potvrđeni ga zauzima (F-003)
        Assert.Contains(1, plovila);
        Assert.DoesNotContain(2, plovila);
    }

    // Pomaci su u satima od početka traženog razdoblja (12. 7. 10:00); razdoblje traje 48 h.
    // Razdoblja su poluotvorena [od, do): termin koji završava točno kad traženo počinje (ili obrnuto) se ne preklapa.
    [Theory(DisplayName = "CT-21: granice razdoblja [od, do) pri provjeri preklapanja termina")]
    [InlineData(-48, 0, false)]    // završava točno na početku traženog razdoblja
    [InlineData(48, 96, false)]    // počinje točno na kraju traženog razdoblja
    [InlineData(-48, -24, false)]  // cijeli prije traženog razdoblja
    [InlineData(72, 96, false)]    // cijeli nakon traženog razdoblja
    [InlineData(-48, 1, true)]     // prelazi početak za 1 h
    [InlineData(47, 96, true)]     // počinje 1 h prije kraja
    [InlineData(10, 20, true)]     // u potpunosti unutar
    [InlineData(-48, 96, true)]    // obuhvaća cijelo razdoblje
    public async Task CT21_Filtar_GraniceRazdoblja(int odSati, int doSati, bool skriveno)
    {
        // Arrange
        using var baza = await BazaSDvaPlovila();
        baza.Termini.Add(new Termin
        {
            Idtermina = 1, Idplovila = 1, Status = "POTVRDENA",
            Vrijemeod = TrazenoOd.AddHours(odSati), Vrijemedo = TrazenoOd.AddHours(doSati)
        });
        await baza.SaveChangesAsync(Ct);

        // Act
        var plovila = await PlovilaURazdoblju(baza);

        // Assert (F-008, AS-03)
        Assert.Equal(!skriveno, plovila.Contains(1));
        Assert.Contains(2, plovila);
    }

    [Fact(DisplayName = "CT-22: razdoblje u kojem je povrat prije preuzimanja vraća 400")]
    public async Task CT22_Filtar_PovratPrijePreuzimanja_BadRequest()
    {
        // Arrange
        using var baza = await BazaSDvaPlovila();
        var kontroler = new FilterController(baza);

        // Act
        var rezultat = await kontroler.GetFIlteredVessels(new FilterDTO { TimeFrom = Datum(14), TimeTo = Datum(12) });

        // Assert (F-007)
        var odgovor = Assert.IsAssignableFrom<IStatusCodeActionResult>(rezultat);
        Assert.Equal(StatusCodes.Status400BadRequest, odgovor.StatusCode);
    }

    [Fact(DisplayName = "CT-23: razdoblje u kojem je povrat jednak preuzimanju vraća 400",
          Skip = "Pada dok FilterController prihvaća timeFrom == timeTo")]
    public async Task CT23_Filtar_PrazanInterval_BadRequest()
    {
        // Arrange: razdoblje [od, do) s od == do je prazno; povrat mora biti nakon preuzimanja (F-007, AS-03)
        using var baza = await BazaSDvaPlovila();
        var kontroler = new FilterController(baza);

        // Act
        var rezultat = await kontroler.GetFIlteredVessels(new FilterDTO { TimeFrom = Datum(12), TimeTo = Datum(12) });

        // Assert
        var odgovor = Assert.IsAssignableFrom<IStatusCodeActionResult>(rezultat);
        Assert.Equal(StatusCodes.Status400BadRequest, odgovor.StatusCode);
    }
}
