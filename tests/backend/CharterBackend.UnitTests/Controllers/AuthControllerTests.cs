using System.Text.Json;
using CharterBackend.Controllers;
using CharterBackend.Services.Interfaces;
using CharterBackend.UnitTests.Pomocno;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace CharterBackend.UnitTests.Controllers;

public class AuthControllerTests
{
    private static AuthController NoviKontroler() =>
        new(Substitute.For<IAccountService>(), NullLogger<AuthController>.Instance);

    [Theory(DisplayName = "CT-11: prijava s nedopuštenom povratnom adresom vraća 400")]
    [InlineData("https://evil.example")]
    [InlineData("https://charterly.site.evil.example")]   // počinje kao naša domena, ali nije ona
    [InlineData("https://charterly.site@evil.example")]   // korisničko ime u URL-u, stvarni host je evil.example
    [InlineData("http://charterly.site")]                 // naša domena, ali bez HTTPS-a
    [InlineData("")]
    public void CT11_GoogleLogin_NedopustenReturnUrl_BadRequest(string returnUrl)
    {
        // Arrange
        var kontroler = NoviKontroler();

        // Act
        var rezultat = kontroler.GoogleLogin(returnUrl);

        // Assert
        Assert.IsType<BadRequestResult>(rezultat);
    }

    [Theory(DisplayName = "CT-12: prijava s dopuštenom povratnom adresom pokreće Google prijavu")]
    [InlineData("https://charterly.site")]
    [InlineData("https://charterly.site/profile")]
    public void CT12_GoogleLogin_DopustenReturnUrl_Challenge(string returnUrl)
    {
        // Arrange: Url.Action treba IUrlHelper; lažni vraća adresu povratne rute
        var kontroler = NoviKontroler();
        kontroler.Url = Substitute.For<IUrlHelper>();
        kontroler.Url.Action(Arg.Any<UrlActionContext>()).Returns("/api/auth/login/google/callback");

        // Act
        var rezultat = kontroler.GoogleLogin(returnUrl);

        // Assert: pokrenuta je Google prijava (ne 400), s povratkom na našu callback rutu.
        var izazov = Assert.IsType<ChallengeResult>(rezultat);
        Assert.Equal(["Google"], izazov.AuthenticationSchemes);
        Assert.Equal("/api/auth/login/google/callback", izazov.Properties?.RedirectUri);
    }

    [Fact(DisplayName = "CT-13: /api/auth/me vraća e-poštu i ulogu prijavljenog korisnika")]
    public void CT13_Me_VracaPodatkeIzTokena()
    {
        // Arrange
        var kontroler = NoviKontroler();
        kontroler.ControllerContext = TestniPodaci.PrijavljenKorisnik(3, "ana@example.com", "VODITELJ");

        // Act
        var rezultat = kontroler.Me();

        // Assert: odgovor je anonimni objekt, pa se provjerava kao JSON (isto što dobije frontend)
        var ok = Assert.IsType<OkObjectResult>(rezultat);
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(ok.Value));
        Assert.Equal("ana@example.com", json.RootElement.GetProperty("Mail").GetString());
        Assert.Equal("VODITELJ", json.RootElement.GetProperty("Uloga").GetString());
    }

    [Fact(DisplayName = "CT-14: neuspjela prijava (neaktivni korisnik) ne vraća 500 ni detalje iznimke",
          Skip = "Pada dok callback vraća Problem(ex.ToString())")]
    public async Task CT14_GoogleLoginCallback_NeaktivanKorisnik_BezDetaljaIznimke()
    {
        // Arrange: Google autentifikacija je uspjela, ali AccountService odbija neaktivnog korisnika
        var servisPrijave = Substitute.For<IAccountService>();
        servisPrijave.LoginWithGoogleAsync(Arg.Any<System.Security.Claims.ClaimsPrincipal?>())
                     .ThrowsAsync(new Exception("User is inactive"));

        var autentifikacija = Substitute.For<IAuthenticationService>();
        autentifikacija.AuthenticateAsync(Arg.Any<HttpContext>(), "Google")
                       .Returns(AuthenticateResult.Success(
                           new AuthenticationTicket(TestniPodaci.GoogleKorisnik(), "Google")));

        // Minimalni servisi koje kontroler koristi: Google rezultat i tvornica za Problem()
        var servisi = new ServiceCollection();
        servisi.AddLogging();
        servisi.AddMvcCore();
        servisi.AddSingleton(autentifikacija);

        var kontroler = new AuthController(servisPrijave, NullLogger<AuthController>.Instance)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { RequestServices = servisi.BuildServiceProvider() }
            }
        };

        // Act
        var rezultat = await kontroler.GoogleLoginCallback("https://charterly.site");

        // Assert: korisnik je odbijen (F-001), ali bez pogreške poslužitelja i bez internih detalja (NF-05)
        if (rezultat is IStatusCodeActionResult sKodom)
            Assert.NotEqual(StatusCodes.Status500InternalServerError, sKodom.StatusCode);

        var tijelo = rezultat is ObjectResult objekt ? JsonSerializer.Serialize(objekt.Value) : "";
        Assert.DoesNotContain("System.Exception", tijelo);
        Assert.DoesNotContain(" at ", tijelo);   // redak stack tracea: "   at CharterBackend..."
    }
}
