using CharterBackend.Utilities;
using System.Globalization;
using static CharterBackend.Dtos.WeatherDTO;

namespace CharterBackend.Mappers
{
    public static class WeatherMapper
    {
        public static List<WeatherDayDTO> ToWeatherDayDTO(this OpenMeteoDaily daily)
        {
            return daily.Days.Select((day, index) =>
            {
                var code = Na(daily.WeatherCode, index);
                var sunrise = Na(daily.Sunrise, index);
                var sunset = Na(daily.Sunset, index);
                return new WeatherDayDTO
                {
                    Date = DateOnly.Parse(day),
                    WeatherCode = code,
                    Condition = code.HasValue ? WeatherCodes.GetDescription(code.Value) : "Nepoznat kod",
                    TempMax = Na(daily.TempMax, index),
                    TempMin = Na(daily.TempMin, index),
                    UvIndexMax = Na(daily.UvIndexMax, index),
                    Sunrise = sunrise == null ? null : DateTime.Parse(sunrise, CultureInfo.InvariantCulture),
                    Sunset = sunset == null ? null : DateTime.Parse(sunset, CultureInfo.InvariantCulture),
                    RainSum = Na(daily.RainSum, index),
                    PrecipitationProbability = Na(daily.PrecipitationProbabilityMax, index),
                    WindSpeedMax = Na(daily.WindSpeedMax, index),
                    WindDirection = Na(daily.WindDirection, index)
                };
            }).ToList();
        }

        // Vrijednost za dan s danim indeksom ili null ako je niz kraći od niza datuma
        private static T? Na<T>(List<T>? values, int index) => values != null && index < values.Count ? values[index] : default;
    }
}
