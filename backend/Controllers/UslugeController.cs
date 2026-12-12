using CharterBackend.Data;
using CharterBackend.Mappers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CharterBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UslugeController:ControllerBase
    {
        private readonly AppDbContext ctx;

        public UslugeController(AppDbContext ctx)
        {
            this.ctx = ctx;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllServices()
        {
            var services = await ctx.Usluge.Select(u => u.ToUslugaDTO()).ToListAsync();

            return Ok(services);
        }
    }
}
