using CharterBackend.Utilities;
using System.Globalization;
using static CharterBackend.Dtos.WeatherDTO;

namespace CharterBackend.Mappers
{
    public static class WeatherMapper
    {
        public static List<WeatherDayDTO> ToWeatherDayDTO(this OpenMeteoDaily daily)
        {
            return daily.Days.Select((day, index) => new WeatherDayDTO
            {
                Date = DateOnly.Parse(day),
                WeatherCode = daily.WeatherCode[index],
                Condition = WeatherCodes.GetDescription(daily.WeatherCode[index]),
                TempMax = daily.TempMax[index],
                TempMin = daily.TempMin[index],
                UvIndexMax = daily.UvIndexMax[index],
                Sunrise = DateTime.Parse(daily.Sunrise[index], CultureInfo.InvariantCulture),
                Sunset = DateTime.Parse(daily.Sunset[index], CultureInfo.InvariantCulture),
                RainSum = daily.RainSum[index],
                PrecipitationProbability = daily.PrecipitationProbabilityMax[index],
                WindSpeedMax = daily.WindSpeedMax[index],
                WindDirection = daily.WindDirection[index]
            }).ToList();
        }
    }
}
