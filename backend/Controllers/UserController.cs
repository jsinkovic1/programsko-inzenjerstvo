using CharterBackend.Data;
using CharterBackend.Dtos;
using CharterBackend.Models;
using CharterBackend.Mappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace CharterBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        private readonly AppDbContext ctx;

        private int? CurrentId =>
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

        public UserController(AppDbContext ctx)
        {
            this.ctx = ctx;
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> GetMe()
        {
            var korisnik = await ctx.Korisnici.Where(k => k.Idkorisnika == CurrentId)
                                              .Select(k => k.ToUserDTO())
                                              .FirstOrDefaultAsync();

            if (korisnik == null) return NotFound("Korisnik nije pronađen");

            return Ok(korisnik);
        }

        [Authorize]
        [HttpPut("me")]
        public async Task<IActionResult> UpdateMe([FromBody] MeUpdateDTO userDto)
        {
            var korisnik = await ctx.Korisnici.FirstOrDefaultAsync(x => x.Idkorisnika == CurrentId);
            if (korisnik is null) return NotFound();

            var mail = userDto.Mail.Trim();
            if (await ctx.Korisnici.AnyAsync(k => k.Mail == mail && k.Idkorisnika != korisnik.Idkorisnika))
                return BadRequest("Korisnik s tim mailom već postoji");

            korisnik.Ime = userDto.Ime.Trim();
            korisnik.Prezime = userDto.Prezime.Trim();
            korisnik.Mail = mail;

            await ctx.SaveChangesAsync();
            return NoContent();
        }

        // Korisnik može deaktivirati svoj račun
        [Authorize]
        [HttpDelete("me")]
        public async Task<IActionResult> DeleteYourself()
        {
            var korisnik = await ctx.Korisnici.FindAsync(CurrentId);

            if (korisnik == null)
            {
                return NotFound();
            }

            korisnik.Aktivan = false;
            await ctx.SaveChangesAsync();

            Response.Cookies.Delete("ACCESS_TOKEN");
            return NoContent();
        }

        // Admin može dohvatiti sve korisnike
        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpGet]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await ctx.Korisnici.OrderBy(k => k.Idkorisnika)
                                     .Select(k => k.ToUserDTO())
                                     .ToListAsync();

            return Ok(users);
        }

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetUser(int id)
        {
            var korisnik = await ctx.Korisnici.FindAsync(id);

            if (korisnik == null) return NotFound("Korisnik nije pronađen");

            return Ok(korisnik.ToUserDTO());
        }

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] UserUpsertDTO userDto)
        {
            var mail = userDto.Mail.Trim();

            if (await ctx.Korisnici.AnyAsync(u => u.Mail == mail)) return BadRequest("Korisnik s tim mailom već postoji.");

            var korisnik = new Korisnik
            {
                Ime = userDto.Ime,
                Prezime = userDto.Prezime,
                Mail = mail,
                Uloga = userDto.Uloga,
                Aktivan = userDto.Aktivan ?? true
            };

            ctx.Korisnici.Add(korisnik);
            await ctx.SaveChangesAsync();

            return CreatedAtAction(nameof(GetUser), new { id = korisnik.Idkorisnika }, korisnik.ToUserDTO());
        }

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UserUpsertDTO userDto)
        {
            var korisnik = await ctx.Korisnici.FindAsync(id);

            if (korisnik == null) return NotFound("Korisnik nije pronađen");

            var mail = userDto.Mail.Trim();

            if (await ctx.Korisnici.AnyAsync(u => u.Mail == mail && u.Idkorisnika != id)) return BadRequest("Korisnik s tim mailom već postoji.");

            korisnik.Ime = userDto.Ime;
            korisnik.Prezime = userDto.Prezime;
            korisnik.Mail = mail;
            korisnik.Uloga = userDto.Uloga;
            korisnik.Aktivan = userDto.Aktivan ?? korisnik.Aktivan;

            await ctx.SaveChangesAsync();

            return NoContent();
        }

        // Admin može deaktivirati korisnika
        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteUser(int id)
        {
            var korisnik = await ctx.Korisnici.FindAsync(id);

            if (korisnik == null)
            {
                return NotFound();
            }

            korisnik.Aktivan = false;
            await ctx.SaveChangesAsync();

            return NoContent();
        }
    }
}
