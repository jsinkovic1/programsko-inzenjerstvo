using CharterBackend.Controllers;
using CharterBackend.UnitTests.Pomocno;
using Microsoft.AspNetCore.Mvc;

namespace CharterBackend.UnitTests.Controllers;

// Unit testovi zovu metode kontrolera izravno, pa NE provjeravaju [Authorize].
// Tko smije zvati koju rutu, provjeravaju CT-18 i API testovi.
public class UserControllerTests
{
    // Token kojim xUnit može prekinuti test (pravilo xUnit1051)
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact(DisplayName = "CT-15: korisnik deaktivira vlastiti račun i briše mu se kolačić")]
    public async Task CT15_DeleteYourself_DeaktiviraIBriseKolacic()
    {
        // Arrange: uz prijavljenog korisnika postoji i drugi korisnik, koji mora ostati aktivan
        using var baza = TestniPodaci.NovaBaza();
        baza.Korisnici.Add(TestniPodaci.Korisnik(id: 4, mail: "ana@example.com"));
        baza.Korisnici.Add(TestniPodaci.Korisnik(id: 5, sub: "google-drugi", mail: "drugi@example.com"));
        await baza.SaveChangesAsync(Ct);
        var kontroler = new UserController(baza)
        {
            ControllerContext = TestniPodaci.PrijavljenKorisnik(4, "ana@example.com", "KORISNIK")
        };

        // Act
        var rezultat = await kontroler.DeleteYourself();

        // Assert
        Assert.IsType<NoContentResult>(rezultat);
        Assert.False((await baza.Korisnici.FindAsync([4], Ct))!.Aktivan);
        Assert.True((await baza.Korisnici.FindAsync([5], Ct))!.Aktivan);

        // Brisanje kolačića = isti kolačić s praznom vrijednošću i rokom u prošlosti
        var kolacic = kontroler.HttpContext.Response.Headers.SetCookie.ToString();
        Assert.StartsWith("ACCESS_TOKEN=;", kolacic);
        Assert.Contains("1970", kolacic);
    }

    [Fact(DisplayName = "CT-16: administrator deaktivira postojećeg korisnika")]
    public async Task CT16_DeleteUser_PostojeciKorisnik_Deaktiviran()
    {
        // Arrange
        using var baza = TestniPodaci.NovaBaza();
        baza.Korisnici.Add(TestniPodaci.Korisnik(id: 1, sub: "admin", mail: "admin@example.com", uloga: "ADMINISTRATOR"));
        baza.Korisnici.Add(TestniPodaci.Korisnik(id: 2, sub: "klijent", mail: "klijent@example.com"));
        await baza.SaveChangesAsync(Ct);
        var kontroler = new UserController(baza)
        {
            ControllerContext = TestniPodaci.PrijavljenKorisnik(1, "admin@example.com", "ADMINISTRATOR")
        };

        // Act
        var rezultat = await kontroler.DeleteUser(2);

        // Assert: deaktiviran je samo traženi korisnik, a ne i administrator
        Assert.IsType<NoContentResult>(rezultat);
        Assert.False((await baza.Korisnici.FindAsync([2], Ct))!.Aktivan);
        Assert.True((await baza.Korisnici.FindAsync([1], Ct))!.Aktivan);
    }

    [Fact(DisplayName = "CT-17: deaktivacija nepostojećeg korisnika vraća 404")]
    public async Task CT17_DeleteUser_NepostojeciKorisnik_NotFound()
    {
        // Arrange
        using var baza = TestniPodaci.NovaBaza();
        var kontroler = new UserController(baza)
        {
            ControllerContext = TestniPodaci.PrijavljenKorisnik(1, "admin@example.com", "ADMINISTRATOR")
        };

        // Act
        var rezultat = await kontroler.DeleteUser(9999);

        // Assert
        Assert.IsType<NotFoundResult>(rezultat);
    }
}
