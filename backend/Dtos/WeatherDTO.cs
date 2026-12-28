using System.Text.Json.Serialization;

namespace CharterBackend.Dtos
{
    public class WeatherDTO
    {
        // Odgovor Open-Meteo API-ja
        public class OpenMeteoResponse
        {
            [JsonPropertyName("daily")]
            public OpenMeteoDaily Daily { get; set; } = new();
        }

        // Open-Meteo za dan bez podatka vraća null, pa su vrijednosti u nizovima nullable
        public class OpenMeteoDaily
        {
            [JsonPropertyName("time")] public List<string> Days { get; set; } = new();
            [JsonPropertyName("weather_code")] public List<int?> WeatherCode { get; set; } = new();
            [JsonPropertyName("temperature_2m_max")] public List<double?> TempMax { get; set; } = new();
            [JsonPropertyName("temperature_2m_min")] public List<double?> TempMin { get; set; } = new();
            [JsonPropertyName("uv_index_max")] public List<double?> UvIndexMax { get; set; } = new();
            [JsonPropertyName("sunrise")] public List<string?> Sunrise { get; set; } = new();
            [JsonPropertyName("sunset")] public List<string?> Sunset { get; set; } = new();
            [JsonPropertyName("rain_sum")] public List<double?> RainSum { get; set; } = new();
            [JsonPropertyName("precipitation_probability_max")] public List<int?> PrecipitationProbabilityMax { get; set; } = new();
            [JsonPropertyName("wind_speed_10m_max")] public List<double?> WindSpeedMax { get; set; } = new();
            [JsonPropertyName("wind_direction_10m_dominant")] public List<int?> WindDirection { get; set; } = new();
        }

        // DTO za pojedinačni dan vremenske prognoze; vrijednost koju vanjski servis nije dao je null
        public class WeatherDayDTO
        {
            public DateOnly Date { get; set; }
            public int? WeatherCode { get; set; }
            public string Condition { get; set; } = null!;
            public double? TempMax { get; set; }
            public double? TempMin { get; set; }
            public double? UvIndexMax { get; set; }
            public DateTime? Sunrise { get; set; }
            public DateTime? Sunset { get; set; }
            public double? RainSum { get; set; }
            public int? PrecipitationProbability { get; set; }
            public double? WindSpeedMax { get; set; }
            public int? WindDirection { get; set; }
        }
    }
}
