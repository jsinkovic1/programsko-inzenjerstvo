using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CharterBackend.Options;
using CharterBackend.Services;
using CharterBackend.UnitTests.Pomocno;
using Microsoft.AspNetCore.Http;
using Microsoft.IdentityModel.Tokens;

namespace CharterBackend.UnitTests.Services;

public class AuthTokenProcessorTests
{
    // Samo testne vrijednosti; ključ mora imati barem 32 znaka (256 bita) za HMAC-SHA256
    private const string TestniKljuc = "testni-kljuc-samo-za-unit-testove-0123456789";

    private static readonly JwtOptions Opcije = new()
    {
        Issuer = "CharterBackend",
        Audience = "CharterFrontend",
        Secret = TestniKljuc
    };

    // Iste provjere koje backend radi u Program.cs (AddJwtBearer)
    private static TokenValidationParameters ParametriProvjere(string kljuc) => new()
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = Opcije.Issuer,
        ValidAudience = Opcije.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(kljuc))
    };

    [Fact(DisplayName = "CT-03: JWT sadrži ID, e-poštu, ulogu i Google identifikator korisnika")]
    public void CT03_GenerateJwtToken_SadrziTvrdnjeKorisnika()
    {
        // Arrange
        var procesor = new AuthTokenProcessor(Opcije, new HttpContextAccessor());
        var korisnik = TestniPodaci.Korisnik(id: 7, sub: "google-sub-7", mail: "ana@example.com", uloga: "ADMINISTRATOR");

        // Act
        var (token, _) = procesor.GenerateJwtToken(korisnik);
        var principal = new JwtSecurityTokenHandler().ValidateToken(token, ParametriProvjere(TestniKljuc), out _);

        // Assert: tvrdnje se čitaju onako kako ih čita backend nakon provjere tokena
        Assert.Equal("7", principal.FindFirstValue(ClaimTypes.NameIdentifier));
        Assert.Equal("ana@example.com", principal.FindFirstValue(ClaimTypes.Email));
        Assert.Equal("ADMINISTRATOR", principal.FindFirstValue(ClaimTypes.Role));
        Assert.Equal("google-sub-7", principal.FindFirstValue("google_sub"));
    }

    [Fact(DisplayName = "CT-04: JWT vrijedi 1 h i ne prolazi provjeru s drugim ključem")]
    public void CT04_GenerateJwtToken_RokIPotpis()
    {
        // Arrange
        var procesor = new AuthTokenProcessor(Opcije, new HttpContextAccessor());
        var prije = DateTime.UtcNow;

        // Act
        var (token, istek) = procesor.GenerateJwtToken(TestniPodaci.Korisnik());
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);

        // Assert: rok je oko 1 h od izdavanja (s malom tolerancijom za trajanje testa)
        Assert.InRange(istek, prije.AddMinutes(59), prije.AddMinutes(61));
        Assert.InRange(jwt.ValidTo, istek.AddSeconds(-1), istek.AddSeconds(1)); // JWT pamti sekunde, bez milisekundi

        // Assert: token potpisan našim ključem ne prolazi provjeru s drugim ključem
        var drugiKljuc = "neki-sasvim-drugi-kljuc-koji-nije-nas-0123456789";
        Assert.ThrowsAny<SecurityTokenException>(() =>
            new JwtSecurityTokenHandler().ValidateToken(token, ParametriProvjere(drugiKljuc), out _));
    }

    [Theory(DisplayName = "CT-05: kolačić ACCESS_TOKEN je HttpOnly, SameSite=Lax, a Secure samo na HTTPS-u")]
    [InlineData("https", true)]
    [InlineData("http", false)]
    public void CT05_WriteAuthTokenAsHttpOnlyCookie_PostavljaZastavice(string shema, bool ocekivanSecure)
    {
        // Arrange
        var http = new DefaultHttpContext();
        http.Request.Scheme = shema;
        var procesor = new AuthTokenProcessor(Opcije, new HttpContextAccessor { HttpContext = http });
        var istek = new DateTime(2030, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        // Act
        procesor.WriteAuthTokenAsHttpOnlyCookie("ACCESS_TOKEN", "abc", istek);
        var kolacic = http.Response.Headers.SetCookie.ToString();

        // Assert
        Assert.StartsWith("ACCESS_TOKEN=abc", kolacic);
        Assert.Contains("httponly", kolacic, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", kolacic, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("expires=Tue, 01 Jan 2030 12:00:00 GMT", kolacic, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(ocekivanSecure, kolacic.Contains("secure", StringComparison.OrdinalIgnoreCase));
    }
}
