using CharterBackend.Services.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Npgsql.EntityFrameworkCore.PostgreSQL.Query.ExpressionTranslators.Internal;

namespace CharterBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class WeatherController : ControllerBase
    {
        private readonly IWeatherService _weatherService;

        public WeatherController(IWeatherService weatherService)
        {
            _weatherService = weatherService;
        }

        [HttpGet("forecast")]
        public async Task<IActionResult> GetWeatherForecast([FromQuery] decimal latitude, [FromQuery] decimal longitude, 
                                                            [FromQuery] DateOnly start_date, [FromQuery] DateOnly end_date)
        {
            if (start_date == DateOnly.MinValue || end_date == DateOnly.MinValue)
            {
                return BadRequest("Datum početka i datum završetka su obavezni.");
            }

            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            if (start_date > end_date)
            {
                return BadRequest("Datum početka mora biti prije datuma završetka");
            }

            if (start_date < today.AddDays(-92) || start_date > today.AddDays(14) || end_date < today.AddDays(-92) || end_date > today.AddDays(14))
            {
                return BadRequest("Datumi moraju biti u rasponu od 92 dana u prošlosti do 15 dana u budućnosti od današnjeg datuma: " + today);
            }

            try
            {
                var forecast = await _weatherService.GetForecast(latitude, longitude, start_date, end_date);
                if (forecast == null)
                    return StatusCode(StatusCodes.Status503ServiceUnavailable, "Vremenska prognoza trenutno nije dostupna");
                return Ok(forecast);
            } 
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                return StatusCode(502, "Vanjski meteorološki servis nije dostupan");
            }
        } 
    }
}
