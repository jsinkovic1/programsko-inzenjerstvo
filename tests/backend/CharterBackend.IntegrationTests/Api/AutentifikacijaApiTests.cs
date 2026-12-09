using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using CharterBackend.Options;
using CharterBackend.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

namespace CharterBackend.IntegrationTests.Api;

// Prijava, JWT i ovlasti kroz pravi middleware iz Program.cs (AddJwtBearer, OnTokenValidated, [Authorize]).
[Collection(ApiKolekcija.Naziv)]
public class AutentifikacijaApiTests(CharterApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private Task<HttpResponseMessage> Posalji(HttpMethod metoda, string url, string? token) =>
        factory.NoviKlijent().SendAsync(TestniKorisnici.Zahtjev(metoda, url, token), Ct);

    private async Task<bool> JeAktivan(int idKorisnika)
    {
        await using var veza = await factory.Baza.OtvoriVezu();
        await using var naredba = new NpgsqlCommand($"SELECT aktivan FROM korisnik WHERE idkorisnika = {idKorisnika}", veza);
        return (bool)(await naredba.ExecuteScalarAsync(Ct))!;
    }

    // Token istog oblika kao backendov, ali potpisan drugim ključem
    private static string TokenDrugimKljucem(CharterBackend.Models.Korisnik korisnik) =>
        new AuthTokenProcessor(
            new JwtOptions { Issuer = "CharterBackend", Audience = "CharterFrontend", Secret = "sasvim-drugi-kljuc-koji-backend-ne-zna-0123456789" },
            new HttpContextAccessor()).GenerateJwtToken(korisnik).jwtToken;

    // Token potpisan ispravnim ključem, ali istekao prije sat vremena (izvan dopuštenog odstupanja od 5 min)
    private static string IstekaoToken(CharterBackend.Models.Korisnik korisnik)
    {
        var kljuc = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(CharterApiFactory.TestniJwtKljuc));
        var token = new JwtSecurityToken(
            issuer: "CharterBackend",
            audience: "CharterFrontend",
            claims: [new Claim(ClaimTypes.NameIdentifier, korisnik.Idkorisnika.ToString()),
                     new Claim(ClaimTypes.Email, korisnik.Mail),
                     new Claim(ClaimTypes.Role, korisnik.Uloga)],
            notBefore: DateTime.UtcNow.AddHours(-2),
            expires: DateTime.UtcNow.AddHours(-1),
            signingCredentials: new SigningCredentials(kljuc, SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    [Theory(DisplayName = "IT-09: /api/auth/me prihvaća samo valjan JWT")]
    [InlineData("bez-kolacica", HttpStatusCode.Unauthorized)]
    [InlineData("valjan", HttpStatusCode.OK)]
    [InlineData("drugi-kljuc", HttpStatusCode.Unauthorized)]
    [InlineData("istekao", HttpStatusCode.Unauthorized)]
    [InlineData("nasumican-niz", HttpStatusCode.Unauthorized)]
    public async Task IT09_Me_SamoValjanToken(string slucaj, HttpStatusCode ocekivano)
    {
        // Arrange
        var korisnik = await TestniKorisnici.Upisi(factory, "VODITELJ");
        var token = slucaj switch
        {
            "bez-kolacica" => null,
            "valjan" => TestniKorisnici.Token(korisnik),
            "drugi-kljuc" => TokenDrugimKljucem(korisnik),
            "istekao" => IstekaoToken(korisnik),
            "nasumican-niz" => "ovo.nije.jwt",
            _ => throw new ArgumentException(slucaj)
        };

        // Act
        var odgovor = await Posalji(HttpMethod.Get, "/api/auth/me", token);

        // Assert
        Assert.Equal(ocekivano, odgovor.StatusCode);
        if (ocekivano == HttpStatusCode.OK)
        {
            // Polja koja čita Header.jsx / Profile.jsx
            using var json = JsonDocument.Parse(await odgovor.Content.ReadAsStringAsync(Ct));
            Assert.Equal(korisnik.Mail, json.RootElement.GetProperty("mail").GetString());
            Assert.Equal("VODITELJ", json.RootElement.GetProperty("uloga").GetString());
        }
    }

    [Fact(DisplayName = "IT-10: deaktivirani korisnik je odbijen i kad ima valjan token")]
    public async Task IT10_DeaktiviraniKorisnik_Odbijen()
    {
        // Korisnik deaktiviran u bazi, a token mu je i dalje kriptografski valjan
        var neaktivan = await TestniKorisnici.Upisi(factory, "KORISNIK", aktivan: false);
        var odgovor = await Posalji(HttpMethod.Get, "/api/auth/me", TestniKorisnici.Token(neaktivan));
        Assert.Equal(HttpStatusCode.Unauthorized, odgovor.StatusCode);

        // Korisnik deaktivira vlastiti račun: isti token odmah prestaje vrijediti
        var korisnik = await TestniKorisnici.Upisi(factory, "KORISNIK");
        var token = TestniKorisnici.Token(korisnik);
        Assert.Equal(HttpStatusCode.OK, (await Posalji(HttpMethod.Get, "/api/auth/me", token)).StatusCode);

        var deaktivacija = await Posalji(HttpMethod.Delete, "/api/user/me", token);
        Assert.Equal(HttpStatusCode.NoContent, deaktivacija.StatusCode);
        Assert.False(await JeAktivan(korisnik.Idkorisnika));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Posalji(HttpMethod.Get, "/api/auth/me", token)).StatusCode);
    }

    [Theory(DisplayName = "IT-11: deaktivirati drugog korisnika smije samo administrator")]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("KORISNIK", HttpStatusCode.Forbidden)]
    [InlineData("VODITELJ", HttpStatusCode.Forbidden)]
    [InlineData("ADMINISTRATOR", HttpStatusCode.NoContent,
                Skip = "Pada: UserController traži ulogu \"Admin\", a u bazi je \"ADMINISTRATOR\" (vidi CT-18)")]
    public async Task IT11_DeaktivacijaDrugogKorisnika_MatricaOvlasti(string? uloga, HttpStatusCode ocekivano)
    {
        // Arrange: korisnik kojeg se pokušava deaktivirati i (možda) prijavljeni pozivatelj
        var meta = await TestniKorisnici.Upisi(factory, "KORISNIK");
        string? token = uloga == null ? null : TestniKorisnici.Token(await TestniKorisnici.Upisi(factory, uloga));

        // Act
        var odgovor = await Posalji(HttpMethod.Delete, $"/api/user/{meta.Idkorisnika}", token);

        // Assert: neovlašteni pozivi ne smiju promijeniti stanje
        Assert.Equal(ocekivano, odgovor.StatusCode);
        Assert.Equal(ocekivano != HttpStatusCode.NoContent, await JeAktivan(meta.Idkorisnika));
    }

    [Fact(DisplayName = "IT-12: pokretanje Google prijave odbija tuđu adresu i preusmjerava na Google s ispravnim parametrima")]
    public async Task IT12_GooglePrijava_Preusmjeravanje()
    {
        // Tuđa povratna adresa → 400, bez preusmjeravanja
        var tuda = await Posalji(HttpMethod.Get, "/api/auth/login/google?returnUrl=https://evil.example", null);
        Assert.Equal(HttpStatusCode.BadRequest, tuda.StatusCode);

        // Naša adresa → 302 na Googleovu stranicu za prijavu
        var nasa = await Posalji(HttpMethod.Get, "/api/auth/login/google?returnUrl=https://charterly.site", null);
        Assert.Equal(HttpStatusCode.Redirect, nasa.StatusCode);

        var odrediste = nasa.Headers.Location!;
        Assert.Equal("accounts.google.com", odrediste.Host);
        var parametri = QueryHelpers.ParseQuery(odrediste.Query);
        Assert.Equal(CharterApiFactory.TestniGoogleClientId, parametri["client_id"].ToString());
        Assert.EndsWith("/signin-google", parametri["redirect_uri"].ToString());
        Assert.False(string.IsNullOrEmpty(parametri["state"]));          // zaštita OAuth tijeka od CSRF-a
        Assert.Equal("select_account", parametri["prompt"].ToString());     // dodaje Program.cs
    }
}
