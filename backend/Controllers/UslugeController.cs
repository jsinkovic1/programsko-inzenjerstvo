using CharterBackend.Data;
using CharterBackend.Dtos;
using CharterBackend.Mappers;
using CharterBackend.Models;
using Microsoft.AspNetCore.Authorization;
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

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var service = await ctx.Usluge.FindAsync(id);

            if (service == null) return NotFound("Usluga nije pronađena");

            return Ok(service.ToUslugaDTO());
        }

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpPost]
        public async Task<IActionResult> CreateService([FromBody] UslugaUpsertDTO dto)
        {
            var service = new Usluga
            {
                Cijenausluge = dto.Cijenausluge,
                Nazivusluge = dto.Nazivusluge,
                PotrebnaSpecijalnost = dto.PotrebnaSpecijalnost
            };

            ctx.Usluge.Add(service);
            await ctx.SaveChangesAsync();

            return CreatedAtAction(nameof(Get), new { id = service.Idusluge }, service.ToUslugaDTO());
        }

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateService(int id, [FromBody] UslugaUpsertDTO dto)
        {
            var service = await ctx.Usluge.FindAsync(id);

            if (service == null) return NotFound("Usluga nije pronađena");

            service.Nazivusluge = dto.Nazivusluge;
            service.Cijenausluge = dto.Cijenausluge;
            service.PotrebnaSpecijalnost = dto.PotrebnaSpecijalnost;

            await ctx.SaveChangesAsync();

            return NoContent();
        }

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteService(int id)
        {
            var service = await ctx.Usluge.FindAsync(id);

            if (service == null) return NotFound("Usluga nije pronađena");

            ctx.Usluge.Remove(service);

            try
            {
                await ctx.SaveChangesAsync();
            } 
            catch (DbUpdateException ex)
            {
                return Conflict("Usluga se ne može obrisati jer je povezana s drugim podacima");
            }

            return NoContent();
        }
    }
}
