using CharterBackend.Data;
using CharterBackend.Dtos;
using CharterBackend.Models;
using CharterBackend.Services;
using CharterBackend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using NSubstitute;

namespace CharterBackend.UnitTests.Services;

// Pravila rezervacija napisana su u servisu (LINQ), pa se testiraju nad InMemory bazom.
// Preklapanje pod istodobnim zahtjevima i ograničenja sheme provjeravaju testovi baze nad PostgreSQL-om.
// Servis uspoređuje termine s DateTime.Now, zato su svi datumi relativni prema današnjem danu.
public class ReservationServiceTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // Svaki test (nova instanca klase) ima svoju InMemory bazu. Novi kontekst nad istom bazom
    // koristi se za provjeru, da se vidi ono što je stvarno spremljeno, a ne praćeni objekti.
    private readonly string _imeBaze = Guid.NewGuid().ToString();

    private AppDbContext Baza() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseInMemoryDatabase(_imeBaze).Options);

    // Dodjela djelatnika nije predmet ovih testova: lažni servis ne potvrđuje rezervacije,
    // a uklanjanje djelatnika uvijek uspijeva
    private static ReservationService Servis(AppDbContext baza)
    {
        var dodjela = Substitute.For<IWorkerAssignmentService>();
        dodjela.RemoveWorkersFromReservation(default).ReturnsForAnyArgs(true);
        return new ReservationService(baza, dodjela);
    }

    private const string MailA = "ana@example.com";
    private const string MailB = "ivo@example.com";

    private static DateTime ZaDana(int dana, int sat = 10) => DateTime.Today.AddDays(dana).AddHours(sat);

    // Katalog: plovilo 1 (350 €/dan, najviše 5 osoba), oprema 1 (25 €/dan) i 2 (50 €/dan),
    // usluga 1 (200 €) i 2 (100 €), klijenti A (ID 1) i B (ID 2)
    private async Task Katalog()
    {
        using var baza = Baza();
        baza.Luke.Add(new Luka { Idluke = 1, Nazivluke = "ACI marina Pula", Mjesto = "Pula", Latituda = 44.87m, Longituda = 13.85m });
        baza.Tipplovila.Add(new Tipplovila { Idtipaplovila = 1, Nazivtipaplovila = "Jedrilica" });
        baza.Proizvodaci.Add(new Proizvodac { Idproizvodaca = 1, Nazivproizvodaca = "Bavaria" });
        baza.Plovila.Add(new Plovilo
        {
            Idplovila = 1, Nazivplovila = "Blue Horizon", Godinaproizvodnje = 2023, Kapacitet = 5, Brojkabina = 2,
            Brojlezajeva = 3, Model = "Bavaria C42", Dnevnacijenanajma = 350m,
            Idluke = 1, Idtipaplovila = 1, Idproizvodaca = 1
        });
        baza.Oprema.Add(new Oprema { Idopreme = 1, Nazivopreme = "SUP daska", Cijenanajma = 25m });
        baza.Oprema.Add(new Oprema { Idopreme = 2, Nazivopreme = "Pomoćni čamac", Cijenanajma = 50m });
        baza.Usluge.Add(new Usluga { Idusluge = 1, Nazivusluge = "Najam skipera", Cijenausluge = 200m });
        baza.Usluge.Add(new Usluga { Idusluge = 2, Nazivusluge = "Završno čišćenje", Cijenausluge = 100m });
        baza.Korisnici.Add(TestniKorisnik(1, MailA));
        baza.Korisnici.Add(TestniKorisnik(2, MailB));
        await baza.SaveChangesAsync(Ct);
    }

    private static Korisnik TestniKorisnik(int id, string mail) => new()
    {
        Idkorisnika = id, GoogleSubject = $"google-sub-{id}", Ime = "Test", Prezime = "Klijent",
        Mail = mail, Uloga = "KORISNIK", Aktivan = true
    };

    // Postojeća rezervacija klijenta A na plovilu 1: 2 osobe, SUP daska × 2 i najam skipera
    private async Task DodajRezervaciju(int id, DateTime od, DateTime @do, string status, decimal iznos = 1400m)
    {
        using var baza = Baza();
        var klijent = await baza.Korisnici.SingleAsync(k => k.Idkorisnika == 1, Ct);
        baza.Termini.Add(new Termin
        {
            Idtermina = id, Idplovila = 1, Vrijemeod = od, Vrijemedo = @do, Status = status,
            Rezervacija = new Rezervacija
            {
                Idtermina = id, Iznos = iznos, Brojosoba = 2, Poslanaobavijest = false,
                Datumkreiranja = DateOnly.FromDateTime(DateTime.Today),
                Korisnici = [klijent],
                DodatnaOprema = [new Imadodatnuopremu { idtermina = id, idopreme = 1, kolicinaopreme = 2, cijenadodatneopreme = 25m }],
                DodatneUsluge = [new Imadodatneusluge { idtermina = id, idusluge = 1, cijenadodatneusluge = 200m }]
            }
        });
        await baza.SaveChangesAsync(Ct);
    }

    private async Task<Rezervacija> Ucitaj(int id)
    {
        using var baza = Baza();
        return await baza.Rezervacije
            .Include(r => r.Termin)
            .Include(r => r.DodatnaOprema)
            .Include(r => r.DodatneUsluge)
            .Include(r => r.Korisnici)
            .SingleAsync(r => r.Idtermina == id, Ct);
    }

    private static ReservationRequestDTO Zahtjev(DateTime od, DateTime @do, int brojOsoba = 2,
                                                 List<DodatnaOpremaDTO>? oprema = null, List<int>? usluge = null) => new()
    {
        Idplovila = 1, Brojosoba = brojOsoba, Vrijemeod = od, Vrijemedo = @do,
        Dodatnaoprema = oprema, DodatneUsluge = usluge
    };

    private static DodatnaOpremaDTO Stavka(int idOpreme, int? kolicina) => new() { idopreme = idOpreme, kolicinaopreme = kolicina };

    [Theory(DisplayName = "CT-26: broj dana najma je započeto 24-satno razdoblje, najmanje jedan dan")]
    [InlineData(3600, 1)]                     // 1 h
    [InlineData(72 * 3600, 3)]                // točno 72 h
    [InlineData(7 * 24 * 3600, 7)]            // točno 7 × 24 h
    [InlineData(7 * 24 * 3600 + 3600, 8)]     // 7 dana i 1 sat
    [InlineData(3 * 24 * 3600 - 1, 3)]        // 00:00 prvog do 23:59:59 trećeg dana, kako šalje frontend
    public async Task CT26_Cijena_BrojDanaNajma(int sekunde, int dana)
    {
        // Arrange
        await Katalog();
        var od = ZaDana(10, 0);

        // Act: samo plovilo, bez dodataka
        using var baza = Baza();
        var cijena = await Servis(baza).CalculatePrice(1, od, od.AddSeconds(sekunde));

        // Assert
        Assert.Equal(350m * dana, cijena);
    }

    [Fact(DisplayName = "CT-27: oprema se naplaćuje po danu najma, a usluga jednokratno")]
    public async Task CT27_Cijena_OpremaPoDanu_UslugaJednokratno()
    {
        // Arrange: 72 h, SUP daska × 2, najam skipera
        await Katalog();
        var od = ZaDana(10);

        // Act
        using var baza = Baza();
        var cijena = await Servis(baza).CalculatePrice(1, od, od.AddHours(72), [Stavka(1, 2)], [1]);

        // Assert: 350 × 3 + 25 × 2 × 3 + 200
        Assert.Equal(1400m, cijena);
    }

    [Theory(DisplayName = "CT-28: izračun cijene odbija neispravan zahtjev s porukom")]
    [InlineData("ispravan zahtjev", true)]
    [InlineData("povrat prije preuzimanja", false)]
    [InlineData("nepostojeće plovilo", false)]
    [InlineData("ista oprema dvaput", false)]
    [InlineData("oprema bez količine", false)]
    [InlineData("oprema s količinom 0", false)]
    [InlineData("nepostojeća oprema", false)]
    [InlineData("nepostojeća usluga", false)]
    public async Task CT28_ProvjeraZaIzracun(string slucaj, bool dopusteno)
    {
        // Arrange
        await Katalog();
        var zahtjev = Zahtjev(ZaDana(10), ZaDana(13), oprema: [Stavka(1, 2)], usluge: [1]);
        switch (slucaj)
        {
            case "povrat prije preuzimanja": (zahtjev.Vrijemeod, zahtjev.Vrijemedo) = (zahtjev.Vrijemedo, zahtjev.Vrijemeod); break;
            case "nepostojeće plovilo": zahtjev.Idplovila = 999; break;
            case "ista oprema dvaput": zahtjev.Dodatnaoprema = [Stavka(1, 1), Stavka(1, 1)]; break;
            case "oprema bez količine": zahtjev.Dodatnaoprema = [Stavka(1, null)]; break;
            case "oprema s količinom 0": zahtjev.Dodatnaoprema = [Stavka(1, 0)]; break;
            case "nepostojeća oprema": zahtjev.Dodatnaoprema = [Stavka(999, 1)]; break;
            case "nepostojeća usluga": zahtjev.DodatneUsluge = [999]; break;
        }

        // Act
        using var baza = Baza();
        var (uspjeh, poruka) = await Servis(baza).CheckPriceConditions(zahtjev);

        // Assert
        Assert.Equal(dopusteno, uspjeh);
        Assert.False(string.IsNullOrWhiteSpace(poruka));
    }

    [Theory(DisplayName = "CT-29: ispravan zahtjev stvara rezervaciju u statusu ZAHTJEV sa spremljenim iznosom")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task CT29_Izrada_Uspjesna(bool sDodacima)
    {
        // Arrange: 72 h, s opremom i uslugom ili bez dodataka (null, kao kad ih klijent ne odabere)
        await Katalog();
        var zahtjev = sDodacima
            ? Zahtjev(ZaDana(10), ZaDana(13), oprema: [Stavka(1, 2)], usluge: [1])
            : Zahtjev(ZaDana(10), ZaDana(13));

        // Act
        using (var baza = Baza())
        {
            var (uspjeh, _) = await Servis(baza).MakeReservation(zahtjev, 1);
            Assert.True(uspjeh);
        }

        // Assert: termin, iznos, klijent i dodaci su spremljeni
        using var provjera = Baza();
        var termin = await provjera.Termini.SingleAsync(Ct);
        Assert.Equal("ZAHTJEV", termin.Status);
        var rezervacija = await Ucitaj(termin.Idtermina);
        Assert.Equal(sDodacima ? 1400m : 1050m, rezervacija.Iznos);
        Assert.Equal(1, Assert.Single(rezervacija.Korisnici).Idkorisnika);
        if (sDodacima)
        {
            var stavka = Assert.Single(rezervacija.DodatnaOprema);
            Assert.Equal((1, 2, 25m), (stavka.idopreme, stavka.kolicinaopreme, stavka.cijenadodatneopreme));
            Assert.Equal(1, Assert.Single(rezervacija.DodatneUsluge).idusluge);
        }
        else
        {
            Assert.Empty(rezervacija.DodatnaOprema);
            Assert.Empty(rezervacija.DodatneUsluge);
        }
    }

    [Theory(DisplayName = "CT-30: neispravan zahtjev se odbija i ništa se ne sprema")]
    [InlineData("prošlo vrijeme")]
    [InlineData("0 osoba")]
    [InlineData("više osoba od kapaciteta")]
    [InlineData("oprema s količinom 0")]
    [InlineData("preklapanje s aktivnim terminom")]
    public async Task CT30_Izrada_Odbijena(string slucaj)
    {
        // Arrange: plovilo 1 već ima zahtjev od 20. do 23. dana
        await Katalog();
        await DodajRezervaciju(1, ZaDana(20), ZaDana(23), "ZAHTJEV");
        var zahtjev = Zahtjev(ZaDana(10), ZaDana(13));
        switch (slucaj)
        {
            case "prošlo vrijeme": (zahtjev.Vrijemeod, zahtjev.Vrijemedo) = (ZaDana(-3), ZaDana(-1)); break;
            case "0 osoba": zahtjev.Brojosoba = 0; break;
            case "više osoba od kapaciteta": zahtjev.Brojosoba = 6; break;
            case "oprema s količinom 0": zahtjev.Dodatnaoprema = [Stavka(1, 0)]; break;
            case "preklapanje s aktivnim terminom": (zahtjev.Vrijemeod, zahtjev.Vrijemedo) = (ZaDana(22), ZaDana(25)); break;
        }

        // Act
        using (var baza = Baza())
        {
            var (uspjeh, poruka) = await Servis(baza).MakeReservation(zahtjev, 1);
            Assert.False(uspjeh);
            Assert.False(string.IsNullOrWhiteSpace(poruka));
        }

        // Assert: i dalje postoji samo početni termin
        using var provjera = Baza();
        Assert.Equal(1, await provjera.Termini.CountAsync(Ct));
    }

    [Fact(DisplayName = "CT-31: izmjena opreme sprema nove količine i ponovno računa iznos, a usluge ostaju")]
    public async Task CT31_Izmjena_Oprema()
    {
        // Arrange: 72 h, SUP daska × 2 i najam skipera
        await Katalog();
        await DodajRezervaciju(1, ZaDana(10), ZaDana(13), "ZAHTJEV");

        // Act: ista stavka s novom količinom i jedna nova stavka
        using (var baza = Baza())
        {
            var izmjena = new EditReservationDTO { Dodatnaoprema = [Stavka(1, 3), Stavka(2, 1)] };
            var (uspjeh, poruka) = await Servis(baza).EditReservation(izmjena, 1, MailA);
            Assert.True(uspjeh, poruka);
        }

        // Assert
        var rezervacija = await Ucitaj(1);
        Assert.Equal([(1, 3), (2, 1)],
            rezervacija.DodatnaOprema.OrderBy(o => o.idopreme).Select(o => (o.idopreme, o.kolicinaopreme)));
        Assert.Equal(1, Assert.Single(rezervacija.DodatneUsluge).idusluge);
        // 350 × 3 + (25 × 3 + 50 × 1) × 3 + 200
        Assert.Equal(1625m, rezervacija.Iznos);
    }

    [Theory(DisplayName = "CT-32: klijent može mijenjati samo rezervaciju u statusu ZAHTJEV")]
    [InlineData("POTVRDENA")]
    [InlineData("OTKAZANA")]
    [InlineData("ZAVRSENA")]
    public async Task CT32_Izmjena_SamoZahtjev(string status)
    {
        // Arrange
        await Katalog();
        await DodajRezervaciju(1, ZaDana(10), ZaDana(13), status);

        // Act
        using (var baza = Baza())
        {
            var (uspjeh, poruka) = await Servis(baza)
                .EditReservation(new EditReservationDTO { Brojosoba = 3 }, 1, MailA);
            Assert.False(uspjeh);
            Assert.False(string.IsNullOrWhiteSpace(poruka));
        }

        // Assert: ništa nije promijenjeno
        var rezervacija = await Ucitaj(1);
        Assert.Equal(2, rezervacija.Brojosoba);
        Assert.Equal(status, rezervacija.Termin.Status);
    }

    [Theory(DisplayName = "CT-33: otkazivanje vraća 200, 400 ili 404 i mijenja status samo kad uspije")]
    [InlineData("ZAHTJEV", 240, "vlastita", 200, "OTKAZANA")]
    [InlineData("POTVRDENA", 240, "vlastita", 200, "OTKAZANA")]
    [InlineData("ZAHTJEV", 12, "vlastita", 400, "ZAHTJEV")]       // manje od 24 h do početka
    [InlineData("OTKAZANA", 240, "vlastita", 400, "OTKAZANA")]
    [InlineData("ZAVRSENA", -96, "vlastita", 400, "ZAVRSENA")]
    [InlineData("ZAHTJEV", 240, "tuđa", 404, "ZAHTJEV")]
    [InlineData("ZAHTJEV", 240, "nepostojeća", 404, "ZAHTJEV")]
    public async Task CT33_Otkazivanje(string status, int satiDoPocetka, string slucaj, int ocekivaniKod, string statusNakon)
    {
        // Arrange
        await Katalog();
        var od = DateTime.Now.AddHours(satiDoPocetka);
        await DodajRezervaciju(1, od, od.AddHours(72), status);
        var id = slucaj == "nepostojeća" ? 999 : 1;
        var mail = slucaj == "tuđa" ? MailB : MailA;

        // Act
        using (var baza = Baza())
        {
            var (kod, poruka) = await Servis(baza).DeleteReservation(id, mail);
            Assert.Equal(ocekivaniKod, kod);
            Assert.False(string.IsNullOrWhiteSpace(poruka));
        }

        // Assert
        Assert.Equal(statusNakon, (await Ucitaj(1)).Termin.Status);
    }
}
