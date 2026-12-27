using CharterBackend.Data;
using CharterBackend.Dtos;
using CharterBackend.Mappers;
using CharterBackend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CharterBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OpremaController: ControllerBase
    {
        private readonly AppDbContext ctx;

        public OpremaController(AppDbContext ctx)
        {
            this.ctx = ctx;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllEquipment()
        {
            var equipment = await ctx.Oprema.Select(o => new
            {
                idopreme = o.Idopreme,
                nazivOpreme = o.Nazivopreme,
                cijenaNajma = o.Cijenanajma
            }).ToListAsync();

            return Ok(equipment);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var eq = await ctx.Oprema.FindAsync(id);

            if (eq == null) return NotFound("Oprema nije pronađena");

            return Ok(eq.ToOpremaDTO());
        }

        //[Authorize(Roles = "ADMINISTRATOR")]
        [HttpPost]
        public async Task<IActionResult> CreateEquipment([FromBody] OpremaUpsertDTO dto)
        {
            var equipment = new Oprema
            {
                Nazivopreme = dto.NazivOpreme,
                Cijenanajma = dto.CijenaNajma
            };

            ctx.Oprema.Add(equipment);
            await ctx.SaveChangesAsync();

            return CreatedAtAction(nameof(Get), new { id =  equipment.Idopreme }, equipment.ToOpremaDTO());
        }

        //[Authorize(Roles = "ADMINISTRATOR")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateEquipment(int id, [FromBody] OpremaUpsertDTO dto)
        {
            var equipment = await ctx.Oprema.FindAsync(id);

            if (equipment == null) return NotFound("Oprema nije pronađena");

            equipment.Cijenanajma = dto.CijenaNajma;
            equipment.Nazivopreme = dto.NazivOpreme;

            await ctx.SaveChangesAsync();

            return NoContent();
        }

        //[Authorize(Roles = "ADMINISTRATOR")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteEquipment(int id)
        {
            var equipment = await ctx.Oprema.FindAsync(id);

            if (equipment == null) return NotFound("Oprema nije pronađena");

            ctx.Remove(equipment);

            try
            {
                await ctx.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                return Conflict("Oprema se ne može obrisati jer je povezana s drugim podacima");
            }

            return NoContent();
        }
    }
}
