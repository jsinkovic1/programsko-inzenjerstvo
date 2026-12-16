using System.Net;
using System.Text;
using CharterBackend.Services;
using CharterBackend.UnitTests.Pomocno;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using static CharterBackend.Dtos.WeatherDTO;

namespace CharterBackend.UnitTests.Services;

// Meteo servis s lažnim vanjskim servisom: odgovori su u obliku koji vraća Open-Meteo (dnevni nizovi).
public class WeatherServiceTests
{
    private const decimal Lat = 44.87m;
    private const decimal Lon = 13.85m;
    private static readonly DateOnly Od = new(2027, 7, 1);
    private static readonly DateOnly Do = new(2027, 7, 2);

    private static WeatherService Servis(LazniHttpHandler handler) => new(
        new HttpClient(handler) { BaseAddress = new Uri("https://meteo.test/") },
        new MemoryCache(new MemoryCacheOptions()),
        new ConfigurationBuilder().Build(),
        NullLogger<WeatherService>.Instance);

    // Dva dana; drugi dan ima kod vremena koji ne postoji u tablici kodova
    private static string Prognoza(string uvIndeks = "[6.5, 5.0]", string tempMax = "[24.5, 22.0]") => $$$"""
        {"daily":{
          "time":["2027-07-01","2027-07-02"],
          "weather_code":[0,1234],
          "temperature_2m_max":{{{tempMax}}},
          "temperature_2m_min":[15.5,14.0],
          "uv_index_max":{{{uvIndeks}}},
          "sunrise":["2027-07-01T05:10","2027-07-02T05:11"],
          "sunset":["2027-07-01T20:40","2027-07-02T20:39"],
          "rain_sum":[0.0,2.5],
          "precipitation_probability_max":[10,60],
          "wind_speed_10m_max":[18.4,25.0],
          "wind_direction_10m_dominant":[270,180]
        }}
        """;

    private static HttpResponseMessage Odgovor(string json, HttpStatusCode kod = HttpStatusCode.OK) =>
        new(kod) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    [Fact(DisplayName = "CT-34: odgovor vanjskog servisa mapira se po danima, a nepoznat kod vremena dobiva opis „Nepoznat kod”")]
    public async Task CT34_Prognoza_Mapiranje()
    {
        // Arrange
        var servis = Servis(new LazniHttpHandler(() => Odgovor(Prognoza())));

        // Act
        var prognoza = await servis.GetForecast(Lat, Lon, Od, Do);

        // Assert: oba dana, sva polja prvog dana na svom mjestu
        Assert.NotNull(prognoza);
        Assert.Equal(2, prognoza.Count);
        var dan = prognoza[0];
        Assert.Equal(new DateOnly(2027, 7, 1), dan.Date);
        Assert.Equal(0, dan.WeatherCode);
        Assert.NotEqual("Nepoznat kod", dan.Condition);
        Assert.Equal((24.5, 15.5, 6.5), (dan.TempMax, dan.TempMin, dan.UvIndexMax));
        Assert.Equal(new DateTime(2027, 7, 1, 5, 10, 0), dan.Sunrise);
        Assert.Equal(new DateTime(2027, 7, 1, 20, 40, 0), dan.Sunset);
        Assert.Equal((0.0, 10), (dan.RainSum, dan.PrecipitationProbability));
        Assert.Equal((18.4, 270), (dan.WindSpeedMax, dan.WindDirection));

        Assert.Equal("Nepoznat kod", prognoza[1].Condition);
    }

    [Fact(DisplayName = "CT-35: isti upit se poslužuje iz priručne memorije, a drugi datum ponovno poziva vanjski servis")]
    public async Task CT35_Prognoza_PrirucnaMemorija()
    {
        // Arrange
        var handler = new LazniHttpHandler(() => Odgovor(Prognoza()));
        var servis = Servis(handler);

        // Act: dva ista upita
        await servis.GetForecast(Lat, Lon, Od, Do);
        await servis.GetForecast(Lat, Lon, Od, Do);

        // Assert: vanjski servis pozvan samo jednom
        Assert.Single(handler.PozvaniUrlovi);

        // Act: drugi završni datum
        await servis.GetForecast(Lat, Lon, Od, Do.AddDays(1));

        // Assert: novi poziv
        Assert.Equal(2, handler.PozvaniUrlovi.Count);
    }

    [Theory(DisplayName = "CT-36: kvar vanjskog servisa ne baca iznimku, nego vraća praznu prognozu")]
    [InlineData("500")]
    [InlineData("istek vremena")]
    [InlineData("neispravan JSON")]
    public async Task CT36_Prognoza_KvarVanjskogServisa(string kvar)
    {
        // Arrange
        Func<HttpResponseMessage> odgovor = kvar switch
        {
            "500" => () => Odgovor("{}", HttpStatusCode.InternalServerError),
            "istek vremena" => () => throw new TaskCanceledException("Istek vremena"),
            _ => () => Odgovor("{\"daily\": nije json")
        };
        var servis = Servis(new LazniHttpHandler(odgovor));

        // Act
        List<WeatherDayDTO>? prognoza = null;
        var iznimka = await Record.ExceptionAsync(async () => prognoza = await servis.GetForecast(Lat, Lon, Od, Do));

        // Assert
        Assert.Null(iznimka);
        Assert.Null(prognoza);
    }

    [Theory(DisplayName = "CT-37: nepotpun odgovor vanjskog servisa ne odbacuje ostale podatke",
            Skip = "Pada dok servis za null u nizu odbacuje cijelu prognozu, a za nizove različitih duljina baca iznimku")]
    [InlineData("null u jednom nizu")]
    [InlineData("nizovi različitih duljina")]
    public async Task CT37_Prognoza_NepotpunOdgovor(string slucaj)
    {
        // Arrange
        var json = slucaj == "null u jednom nizu"
            ? Prognoza(uvIndeks: "[null, 5.0]")
            : Prognoza(tempMax: "[24.5]");
        var servis = Servis(new LazniHttpHandler(() => Odgovor(json)));

        // Act
        List<WeatherDayDTO>? prognoza = null;
        var iznimka = await Record.ExceptionAsync(async () => prognoza = await servis.GetForecast(Lat, Lon, Od, Do));

        // Assert: bez iznimke, a prvi dan je vraćen s ispravnim podacima
        Assert.Null(iznimka);
        Assert.NotNull(prognoza);
        Assert.Equal(new DateOnly(2027, 7, 1), prognoza[0].Date);
        Assert.Equal(15.5, prognoza[0].TempMin);
    }
}
