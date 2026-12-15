using CharterBackend.Mappers;
using CharterBackend.Services.Interfaces;
using CharterBackend.Utilities;
using Microsoft.Extensions.Caching.Memory;
using System.Globalization;
using System.Text.Json;
using static CharterBackend.Dtos.WeatherDTO;
using static System.Net.WebRequestMethods;

namespace CharterBackend.Services
{
    public class WeatherService : IWeatherService
    {
        private readonly HttpClient _client;
        private readonly IMemoryCache _cache;
        private readonly TimeSpan _ttl;
        private readonly ILogger<WeatherService> _logger;
        private const string DailyParams = "weather_code,temperature_2m_max,temperature_2m_min,uv_index_max,sunrise,sunset,rain_sum,precipitation_probability_max,wind_speed_10m_max,wind_direction_10m_dominant";

        public WeatherService(HttpClient client, IMemoryCache cache, IConfiguration config, ILogger<WeatherService> logger)
        {
            _client = client;
            _cache = cache;
            _ttl = TimeSpan.FromMinutes(config.GetValue("Meteo:CacheMinutes", 15));
            _logger = logger;
        }

        public async Task<List<WeatherDayDTO>?> GetForecast(decimal latitude, decimal longitude, DateOnly start_date, DateOnly end_date)
        {
            var lat = latitude.ToString(CultureInfo.InvariantCulture);
            var lon = longitude.ToString(CultureInfo.InvariantCulture);

            var key = $"forecast:{lat}:{lon}:{start_date:yyyy-MM-dd}:{end_date:yyyy-MM-dd}";

            try
            {
                // Provjerava se postoji li već spremljeni rezultat u cacheu, ako ne postoji, dohvaća se s vanjskog servisa i sprema u cache
                return await _cache.GetOrCreateAsync(key, async entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = _ttl;

                    var url = $"v1/forecast?latitude={latitude}&longitude={longitude}" +
                              $"&daily={DailyParams}" +
                              $"&timezone=auto&start_date={start_date:yyyy-MM-dd}&end_date={end_date:yyyy-MM-dd}";

                    using var response = await _client.GetAsync(url);
                    response.EnsureSuccessStatusCode();

                    await using var stream = await response.Content.ReadAsStreamAsync();
                    var data = await JsonSerializer.DeserializeAsync<OpenMeteoResponse>(stream);

                    if (data?.Daily == null || data.Daily.Days.Count == 0)
                        return null;

                    return data.Daily.ToWeatherDayDTO();
                });
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
            {
                _logger.LogError(ex, "Dohvat vremenske prognoze nije uspio");
                return null;
            }
        }

    }
}
