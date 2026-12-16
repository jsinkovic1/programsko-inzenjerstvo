using System.Security.Claims;
using CharterBackend.Data;
using CharterBackend.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CharterBackend.UnitTests.Pomocno;

// Zajedničke pomoćne metode za jedinične testove
public static class TestniPodaci
{
    // Svaki poziv vraća novu, praznu InMemory bazu (jedinstveno ime),
    // pa testovi ne dijele podatke i ne ovise o redoslijedu izvođenja.
    public static AppDbContext NovaBaza()
    {
        var opcije = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(opcije);
    }

    public static Korisnik Korisnik(int id = 1, string sub = "google-sub-1", string mail = "ana@example.com",
                                    string uloga = "KORISNIK", bool aktivan = true) => new()
    {
        Idkorisnika = id,
        GoogleSubject = sub,
        Ime = "Ana",
        Prezime = "Anić",
        Mail = mail,
        Uloga = uloga,
        Aktivan = aktivan
    };

    // Identitet kakav Google handler predaje AccountServiceu nakon uspješne prijave
    public static ClaimsPrincipal GoogleKorisnik(string? sub = "google-sub-1", string? mail = "ana@example.com",
                                                 string ime = "Ana", string prezime = "Anić")
    {
        var tvrdnje = new List<Claim>
        {
            new(ClaimTypes.GivenName, ime),
            new(ClaimTypes.Surname, prezime)
        };
        if (sub != null) tvrdnje.Add(new Claim(ClaimTypes.NameIdentifier, sub));
        if (mail != null) tvrdnje.Add(new Claim(ClaimTypes.Email, mail));

        return new ClaimsPrincipal(new ClaimsIdentity(tvrdnje, "Google"));
    }

    // Kontekst kontrolera s prijavljenim korisnikom, kakvog backend dobije iz JWT-a
    public static ControllerContext PrijavljenKorisnik(int id, string mail, string uloga) => new()
    {
        HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, id.ToString()),
                new Claim(ClaimTypes.Email, mail),
                new Claim(ClaimTypes.Role, uloga)
            }, "Test"))
        }
    };
}
