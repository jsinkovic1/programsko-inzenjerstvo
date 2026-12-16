using CharterBackend.Models;
using CharterBackend.Options;
using CharterBackend.Services;
using Microsoft.AspNetCore.Http;
using Npgsql;

namespace CharterBackend.IntegrationTests.Api;

// Prijava u API testovima bez Googlea: korisnik se upiše u bazu, a token mu izradi
// isti AuthTokenProcessor koji koristi backend, potpisan testnim ključem iz factoryja.
public static class TestniKorisnici
{
    private static readonly JwtOptions Opcije = new()
    {
        Issuer = "CharterBackend",       // iste vrijednosti kao appsettings.json
        Audience = "CharterFrontend",
        Secret = CharterApiFactory.TestniJwtKljuc
    };

    // Upisuje korisnika s jedinstvenim Google identifikatorom i e-poštom te vraća korisnika s ID-om iz baze
    public static async Task<Korisnik> Upisi(CharterApiFactory factory, string uloga, bool aktivan = true)
    {
        var oznaka = Guid.NewGuid().ToString("N")[..12];
        var korisnik = new Korisnik
        {
            GoogleSubject = $"api-test-{oznaka}",
            Ime = "Api",
            Prezime = "Test",
            Mail = $"{oznaka}@example.com",
            Uloga = uloga,
            Aktivan = aktivan
        };

        await using var veza = await factory.Baza.OtvoriVezu();
        await using var naredba = new NpgsqlCommand(
            "INSERT INTO korisnik (googlesubject, ime, prezime, mail, aktivan, uloga) " +
            "VALUES (@sub, @ime, @prezime, @mail, @aktivan, @uloga) RETURNING idkorisnika", veza);
        naredba.Parameters.AddWithValue("sub", korisnik.GoogleSubject);
        naredba.Parameters.AddWithValue("ime", korisnik.Ime);
        naredba.Parameters.AddWithValue("prezime", korisnik.Prezime);
        naredba.Parameters.AddWithValue("mail", korisnik.Mail);
        naredba.Parameters.AddWithValue("aktivan", korisnik.Aktivan);
        naredba.Parameters.AddWithValue("uloga", korisnik.Uloga);
        korisnik.Idkorisnika = (int)(await naredba.ExecuteScalarAsync())!;
        return korisnik;
    }

    public static string Token(Korisnik korisnik) =>
        new AuthTokenProcessor(Opcije, new HttpContextAccessor()).GenerateJwtToken(korisnik).jwtToken;

    // Zahtjev s kolačićem ACCESS_TOKEN, kao što ga šalje preglednik nakon prijave
    public static HttpRequestMessage Zahtjev(HttpMethod metoda, string url, string? token)
    {
        var zahtjev = new HttpRequestMessage(metoda, url);
        if (token != null)
            zahtjev.Headers.Add("Cookie", $"ACCESS_TOKEN={token}");
        return zahtjev;
    }
}
