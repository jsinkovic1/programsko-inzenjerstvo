using CharterBackend.Data;
using CharterBackend.Dtos;
using CharterBackend.Mappers;
using CharterBackend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;

namespace CharterBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class LukaController: ControllerBase
    {
        private readonly AppDbContext ctx;
        public LukaController(AppDbContext ctx) 
        {
            this.ctx = ctx;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllHarbors()
        {
            List<LukaDTO> harbors;

            try
            {
                harbors = await ctx.Luke.Select(h => h.ToLukaDTO()).ToListAsync();
            }
            catch (DbException ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do greške prilikom dohvaćanja podataka");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do neočekivane greške na serveru");
            }

            return Ok(harbors);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetHarborById(int id)
        {
            LukaDTO? harbor;

            try
            {
                harbor = await ctx.Luke.Where(h => h.Idluke == id).Select(h => h.ToLukaDTO()).FirstOrDefaultAsync();
            }
            catch (DbException ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do greške prilikom dohvaćanja podataka");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do neočekivane greške na serveru");
            }

            if (harbor == null) return NotFound("Luka nije pronađena");

            return Ok(harbor);
        }

        [HttpGet("{id:int}/plovila")]
        public async Task<IActionResult> GetVesselsInHarbor(int id)
        {
            Luka? harbor;
            try
            {
                harbor = await ctx.Luke.Include(h => h.Plovila).Where(h => h.Idluke == id).FirstOrDefaultAsync();
            }
            catch (DbException)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do greške prilikom dohvaćanja podataka");
            }
            catch (Exception)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do neočekivane greške na serveru");
            }
            if (harbor == null) return NotFound("Luka nije pronađena");

            var vessels = harbor.Plovila.Select(v => v.ToPloviloDTO());

            return Ok(vessels);
        }

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpPost]
        public async Task<IActionResult> CreateHarbour(LukaCreateDTO harborDto)
        {
            var harbor = new Luka
            {
                Nazivluke = harborDto.Nazivluke,
                Mjesto = harborDto.Mjesto,
                Latituda = harborDto.Latituda,
                Longituda = harborDto.Longituda
            };

            ctx.Luke.Add(harbor);
            await ctx.SaveChangesAsync();

            return CreatedAtAction(nameof(GetHarborById), new { id = harbor.Idluke }, harbor.ToLukaDTO());
        }

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> UpdateHarbour(int id, [FromBody] LukaCreateDTO harborDto)
        {
            var harbor = await ctx.Luke.FindAsync(id);

            if (harbor == null) return NotFound("Luka nije pronađena");
            
            harbor.Nazivluke = harborDto.Nazivluke;
            harbor.Mjesto = harborDto.Mjesto;
            harbor.Latituda = harborDto.Latituda;
            harbor.Longituda = harborDto.Longituda;

            await ctx.SaveChangesAsync();

            return NoContent();
        }

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteHarbour(int id)
        {
            var harbor = await ctx.Luke.FindAsync(id);
            
            if (harbor == null) return NotFound("Luka nije pronađena");

            ctx.Luke.Remove(harbor);

            try
            {
                await ctx.SaveChangesAsync();
            }
            catch (DbUpdateException ex)
            {
                return Conflict("Luka se ne može obrisati jer je povezana s drugim podacima");
            }
            
            return NoContent();
        }
    }
}
