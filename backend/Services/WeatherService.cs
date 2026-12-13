using CharterBackend.Services.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;
using static System.Net.WebRequestMethods;

namespace CharterBackend.Services
{
    public class WeatherService : IWeatherService
    {
        private readonly HttpClient _client;
        private readonly IMemoryCache _cache;
        private readonly TimeSpan _ttl;

        public WeatherService(HttpClient client, IMemoryCache cache, IConfiguration config)
        {
            _client = client;
            _cache = cache;
            _ttl = TimeSpan.FromMinutes(config.GetValue("Meteo:CacheMinutes", 15));
        }

        public async Task<JsonElement> GetForecast(decimal latitude, decimal longitude, DateOnly start_date, DateOnly end_date)
        {
            var key = $"forecast:{latitude}:{longitude}:{start_date:yyyy-MM-dd}:{end_date:yyyy-MM-dd}";

            // Provjerava se postoji li već spremljeni rezultat u cacheu, ako ne postoji, dohvaća se s vanjskog servisa i sprema u cache
            return await _cache.GetOrCreateAsync(key, async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = _ttl;

                var url = $"v1/forecast?latitude={latitude}&longitude={longitude}" +
                          $"&daily=temperature_2m_max,temperature_2m_min,uv_index_max,sunrise,sunset,rain_sum,precipitation_probability_max,wind_speed_10m_max,wind_direction_10m_dominant" +
                          $"&timezone=auto&start_date={start_date:yyyy-MM-dd}&end_date={end_date:yyyy-MM-dd}";

                using var response = await _client.GetAsync(url);
                response.EnsureSuccessStatusCode();

                await using var stream = await response.Content.ReadAsStreamAsync();
                return await JsonSerializer.DeserializeAsync<JsonElement>(stream);
            });
        }

    }
}
