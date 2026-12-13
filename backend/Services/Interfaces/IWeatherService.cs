using System.Text.Json;

namespace CharterBackend.Services.Interfaces
{
    public interface IWeatherService
    {
        Task<JsonElement> GetForecast(decimal latitude, decimal longitude, DateOnly start_date, DateOnly end_date);
    }
}
