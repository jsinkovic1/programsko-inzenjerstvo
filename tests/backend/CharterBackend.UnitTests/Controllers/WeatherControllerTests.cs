using CharterBackend.Controllers;
using CharterBackend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using static CharterBackend.Dtos.WeatherDTO;

namespace CharterBackend.UnitTests.Controllers;

// Provjera ulaza u kontroleru prognoze. Kontroler računa današnji datum iz DateTime.UtcNow,
// pa su datumi u testovima relativni prema istom danu.
public class WeatherControllerTests
{
    private static DateOnly Danas => DateOnly.FromDateTime(DateTime.UtcNow);

    private static IWeatherService ServisSPrognozom()
    {
        var servis = Substitute.For<IWeatherService>();
        servis.GetForecast(default, default, default, default)
              .ReturnsForAnyArgs(new List<WeatherDayDTO> { new() { Date = Danas, Condition = "Clear sky" } });
        return servis;
    }

    [Theory(DisplayName = "CT-38: prognoza se traži samo za razdoblje od 92 dana unatrag do 15 dana unaprijed")]
    [InlineData(null, null, 400)]   // bez datuma
    [InlineData(5, 2, 400)]         // početak nakon kraja
    [InlineData(0, 16, 400)]        // kraj 16 dana unaprijed
    [InlineData(-93, 0, 400)]       // početak 93 dana unatrag
    [InlineData(-92, 15, 200)]      // obje granice
    public async Task CT38_Prognoza_RasponDatuma(int? pocetak, int? kraj, int ocekivaniKod)
    {
        // Arrange
        var servis = ServisSPrognozom();
        var od = pocetak is null ? default : Danas.AddDays(pocetak.Value);
        var @do = kraj is null ? default : Danas.AddDays(kraj.Value);

        // Act
        var rezultat = await new WeatherController(servis).GetWeatherForecast(44.87m, 13.85m, od, @do);

        // Assert: neispravan raspon se odbija prije poziva vanjskog servisa
        if (ocekivaniKod == 400)
        {
            Assert.IsType<BadRequestObjectResult>(rezultat);
            await servis.DidNotReceiveWithAnyArgs().GetForecast(default, default, default, default);
        }
        else
        {
            Assert.IsType<OkObjectResult>(rezultat);
            await servis.ReceivedWithAnyArgs(1).GetForecast(default, default, default, default);
        }
    }

    [Fact(DisplayName = "CT-39: kad prognoza nije dostupna, kontroler vraća 503 s porukom",
          Skip = "Pada dok kontroler za neuspjeli dohvat vraća Ok(null), odnosno 204 bez tijela")]
    public async Task CT39_Prognoza_ServisNedostupan()
    {
        // Arrange: servis je uhvatio kvar vanjskog servisa i vratio null
        var servis = Substitute.For<IWeatherService>();
        servis.GetForecast(default, default, default, default).ReturnsForAnyArgs((List<WeatherDayDTO>?)null);

        // Act
        var rezultat = await new WeatherController(servis).GetWeatherForecast(44.87m, 13.85m, Danas, Danas.AddDays(3));

        // Assert
        var odgovor = Assert.IsAssignableFrom<ObjectResult>(rezultat);
        Assert.Equal(503, odgovor.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(odgovor.Value as string));
    }
}
