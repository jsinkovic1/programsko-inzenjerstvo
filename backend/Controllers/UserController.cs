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
        public async Task<IActionResult> UpdateMe(UserDTO userDto)
        {
            var k = await ctx.Korisnici.FirstOrDefaultAsync(x => x.Idkorisnika == CurrentId);
            if (k is null) return NotFound();

            k.Ime = userDto.Ime.Trim();
            k.Prezime = userDto.Prezime.Trim();
            k.Mail = userDto.Mail.Trim();

            await ctx.SaveChangesAsync();
            return NoContent();
        }

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpPost]
        public async Task<IActionResult> CreateUser([FromBody] UserDTO userDto)
        {
            if (ctx.Korisnici.Any(u => u.Mail == userDto.Mail)) return BadRequest("Korisnik s tim mailom već postoji.");

            var korisnik = new Korisnik
            {
                Ime = userDto.Ime,
                Prezime = userDto.Prezime,
                Mail = userDto.Mail,
                Uloga = userDto.Uloga,
                Aktivan = true
            };

            ctx.Korisnici.Add(korisnik);
            await ctx.SaveChangesAsync();

            return CreatedAtAction(nameof(CreateUser), new { id = korisnik.Idkorisnika }, korisnik);
        }

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateUser(int id, [FromBody] UserDTO userDto)
        {
            var korisnik = await ctx.Korisnici.FindAsync(id);

            if (korisnik == null) return NotFound("Korisnik nije pronađen");

            korisnik.Ime = userDto.Ime;
            korisnik.Prezime = userDto.Prezime;
            korisnik.Mail = userDto.Mail;
            korisnik.Uloga = userDto.Uloga;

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
        
        // Admin može dohvatiti sve korisnike
        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpGet]
        public async Task<IActionResult> GetAllUsers(int id)
        {
            var users = ctx.Korisnici.Select(k => k.ToUserDTO());

            return Ok(users);
        }

        // Korisnik može deaktivirati svoj račun
        [Authorize]
        [HttpDelete("me")]
        public async Task<IActionResult> DeleteYourself()
        {
            // User je trenutno prijavljeni korisnik, a njegov ID se dohvaća iz tokena
            var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

            var korisnik = await ctx.Korisnici.FindAsync(id);

            if (korisnik == null)
            {
                return NotFound();
            }

            korisnik.Aktivan = false;
            await ctx.SaveChangesAsync();

            Response.Cookies.Delete("ACCESS_TOKEN");
            return NoContent();
        }
    }
}
