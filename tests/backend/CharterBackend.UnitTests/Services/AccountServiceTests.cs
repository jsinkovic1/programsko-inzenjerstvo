using System.Security.Claims;
using CharterBackend.Models;
using CharterBackend.Services;
using CharterBackend.Services.Interfaces;
using CharterBackend.UnitTests.Pomocno;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace CharterBackend.UnitTests.Services;

public class AccountServiceTests
{
    // Token kojim xUnit može prekinuti test (pravilo xUnit1051)
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static readonly DateTime Istek = new(2030, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    // Lažni procesor tokena: uvijek vraća isti token, a NSubstitute bilježi pozive
    private static IAuthTokenProcessor LazniProcesor()
    {
        var procesor = Substitute.For<IAuthTokenProcessor>();
        procesor.GenerateJwtToken(Arg.Any<Korisnik>()).Returns(("testni-token", Istek));
        return procesor;
    }

    [Fact(DisplayName = "CT-06: prva prijava stvara aktivnog klijenta i zapisuje kolačić")]
    public async Task CT06_LoginWithGoogle_NoviKorisnik_StvaraKlijenta()
    {
        // Arrange
        using var baza = TestniPodaci.NovaBaza();
        var procesor = LazniProcesor();
        var servis = new AccountService(baza, procesor, NullLogger<AccountService>.Instance);

        // Act
        await servis.LoginWithGoogleAsync(TestniPodaci.GoogleKorisnik(sub: "google-novi", mail: "novi@example.com",
                                                                     ime: "Ivo", prezime: "Ivić"));

        // Assert
        var korisnik = Assert.Single(await baza.Korisnici.ToListAsync(Ct));
        Assert.Equal("google-novi", korisnik.GoogleSubject);
        Assert.Equal("novi@example.com", korisnik.Mail);
        Assert.Equal("Ivo", korisnik.Ime);
        Assert.Equal("Ivić", korisnik.Prezime);
        Assert.Equal("KORISNIK", korisnik.Uloga);
        Assert.True(korisnik.Aktivan);

        // Token je izrađen baš za novostvorenog korisnika i zapisan u kolačić
        procesor.Received(1).GenerateJwtToken(Arg.Is<Korisnik>(k => k.GoogleSubject == "google-novi"));
        procesor.Received(1).WriteAuthTokenAsHttpOnlyCookie("ACCESS_TOKEN", "testni-token", Istek);
    }

    [Fact(DisplayName = "CT-07: ponovna prijava ne stvara novi račun i ne mijenja ulogu")]
    public async Task CT07_LoginWithGoogle_PostojeciKorisnik_ZadrzavaUlogu()
    {
        // Arrange: korisnik kojem je administrator već dodijelio ulogu skipera
        using var baza = TestniPodaci.NovaBaza();
        baza.Korisnici.Add(TestniPodaci.Korisnik(id: 5, sub: "google-skiper", uloga: "SKIPER"));
        await baza.SaveChangesAsync(Ct);
        var procesor = LazniProcesor();
        var servis = new AccountService(baza, procesor, NullLogger<AccountService>.Instance);

        // Act
        await servis.LoginWithGoogleAsync(TestniPodaci.GoogleKorisnik(sub: "google-skiper"));

        // Assert
        var korisnik = Assert.Single(await baza.Korisnici.ToListAsync(Ct));
        Assert.Equal(5, korisnik.Idkorisnika);
        Assert.Equal("SKIPER", korisnik.Uloga);
        procesor.Received(1).WriteAuthTokenAsHttpOnlyCookie("ACCESS_TOKEN", "testni-token", Istek);
    }

    [Fact(DisplayName = "CT-08: korisnik se prepoznaje po Google identifikatoru, a ne po e-pošti")]
    public async Task CT08_LoginWithGoogle_PromijenjenaEposta_IstiRacun()
    {
        // Arrange: korisnik je na Google računu promijenio e-poštu, a sub je ostao isti
        using var baza = TestniPodaci.NovaBaza();
        baza.Korisnici.Add(TestniPodaci.Korisnik(id: 9, sub: "google-isti", mail: "stara@example.com"));
        await baza.SaveChangesAsync(Ct);
        var procesor = LazniProcesor();
        var servis = new AccountService(baza, procesor, NullLogger<AccountService>.Instance);

        // Act
        await servis.LoginWithGoogleAsync(TestniPodaci.GoogleKorisnik(sub: "google-isti", mail: "nova@example.com"));

        // Assert: nije stvoren novi račun; prijavljen je postojeći korisnik
        var korisnik = Assert.Single(await baza.Korisnici.ToListAsync(Ct));
        Assert.Equal(9, korisnik.Idkorisnika);
        procesor.Received(1).GenerateJwtToken(Arg.Is<Korisnik>(k => k.Idkorisnika == 9));
    }

    [Fact(DisplayName = "CT-09: neaktivni korisnik se ne može prijaviti")]
    public async Task CT09_LoginWithGoogle_NeaktivanKorisnik_Odbijen()
    {
        // Arrange
        using var baza = TestniPodaci.NovaBaza();
        baza.Korisnici.Add(TestniPodaci.Korisnik(sub: "google-neaktivan", aktivan: false));
        await baza.SaveChangesAsync(Ct);
        var procesor = LazniProcesor();
        var servis = new AccountService(baza, procesor, NullLogger<AccountService>.Instance);

        // Act + Assert: bilo koja iznimka (ThrowsAny), da test ne ovisi o točnom tipu koji backend baca
        await Assert.ThrowsAnyAsync<Exception>(() =>
            servis.LoginWithGoogleAsync(TestniPodaci.GoogleKorisnik(sub: "google-neaktivan")));

        // Kolačić s tokenom ne smije biti zapisan
        procesor.DidNotReceive().WriteAuthTokenAsHttpOnlyCookie(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<DateTime>());
    }

    [Theory(DisplayName = "CT-10: prijava bez potrebnih podataka iz Googlea je odbijena")]
    [InlineData("bez-identiteta")]
    [InlineData("bez-sub")]
    [InlineData("bez-eposte")]
    public async Task CT10_LoginWithGoogle_NedostajuPodaci_Odbijeno(string slucaj)
    {
        // Arrange
        using var baza = TestniPodaci.NovaBaza();
        var procesor = LazniProcesor();
        var servis = new AccountService(baza, procesor, NullLogger<AccountService>.Instance);
        ClaimsPrincipal? principal = slucaj switch
        {
            "bez-identiteta" => null,
            "bez-sub" => TestniPodaci.GoogleKorisnik(sub: null),
            "bez-eposte" => TestniPodaci.GoogleKorisnik(mail: null),
            _ => throw new ArgumentException(slucaj)
        };

        // Act + Assert
        await Assert.ThrowsAnyAsync<Exception>(() => servis.LoginWithGoogleAsync(principal));
        Assert.Empty(await baza.Korisnici.ToListAsync(Ct));
        procesor.DidNotReceive().WriteAuthTokenAsHttpOnlyCookie(Arg.Any<string>(), Arg.Any<string>(), Arg.Any<DateTime>());
    }
}
