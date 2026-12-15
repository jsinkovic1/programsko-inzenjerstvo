using System.Text.Json;
using static CharterBackend.Dtos.WeatherDTO;

namespace CharterBackend.Services.Interfaces
{
    public interface IWeatherService
    {
        Task<List<WeatherDayDTO>?> GetForecast(decimal latitude, decimal longitude, DateOnly start_date, DateOnly end_date);
    }
}
