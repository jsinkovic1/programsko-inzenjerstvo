using CharterBackend.Data;
using CharterBackend.Dtos;
using CharterBackend.Mappers;
using CharterBackend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace CharterBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class NedostupniTerminiController : ControllerBase
    {
        private readonly AppDbContext ctx;
        private readonly ILogger<NedostupniTerminiController> logger;

        public NedostupniTerminiController(AppDbContext ctx, ILogger<NedostupniTerminiController> logger)
        {
            this.ctx = ctx;
            this.logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var unavailableTerms = await ctx.Nedostupnitermini.Include(t => t.Termin)
                                                              .OrderBy(t => t.Termin.Vrijemeod)
                                                              .Select(t => t.ToNedostupniTerminiDTO())
                                                              .ToListAsync();

            return Ok(unavailableTerms);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Get(int id)
        {
            var term = await ctx.Nedostupnitermini.Include(t => t.Termin)
                                                  .FirstOrDefaultAsync(t => t.Idtermina == id);

            if (term == null) return NotFound("Termin nije pronađen");

            return Ok(term.ToNedostupniTerminiDTO());
        }

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpPost]
        public Task<IActionResult> CreateUnavailableTerms([FromBody] NedostupniTerminiUpsertDTO dto) => Save(null, dto);

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpPut("{id:int}")]
        public Task<IActionResult> UpdateUnavailableTerms(int id, [FromBody] NedostupniTerminiUpsertDTO dto) => Save(id, dto);

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteUnavailableTerms(int id)
        {
            var entry = await ctx.Nedostupnitermini.Include(n => n.Termin)
                                                   .FirstOrDefaultAsync(n => n.Idtermina == id);

            if (entry == null) return NotFound("Termin nije pronađen");

            ctx.Nedostupnitermini.Remove(entry);
            ctx.Termini.Remove(entry.Termin);
            await ctx.SaveChangesAsync();

            return NoContent();
        }


        private async Task<IActionResult> Save(int? idTermina, NedostupniTerminiUpsertDTO dto)
        {
            var fromTime = DateTime.SpecifyKind(dto.VrijemeOd, DateTimeKind.Unspecified);
            var toTime = DateTime.SpecifyKind(dto.VrijemeDo, DateTimeKind.Unspecified);

            if (fromTime >= toTime) return BadRequest("Kraj mora biti nakon početka");

            if (!await ctx.Plovila.AnyAsync(p => p.Idplovila == dto.Idplovila)) return NotFound("Plovilo nije pronađeno");

            var now = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Europe/Zagreb");
            now = DateTime.SpecifyKind(now, DateTimeKind.Unspecified);

            await using var tx = await ctx.Database.BeginTransactionAsync();

            Nedostupnitermin? entry = null;

            if (idTermina != null)
            {
                entry = await ctx.Nedostupnitermini.Include(t => t.Termin).FirstOrDefaultAsync(t => t.Idtermina == idTermina);

                if (entry == null) return NotFound("Termin nije pronađen");
            }

            var preklapanja = await ctx.Termini
                .Where(t => t.Idplovila == dto.Idplovila
                         && (t.Status == "ZAHTJEV" || t.Status == "POTVRDENA")
                         && t.Vrijemeod < toTime
                         && t.Vrijemedo > fromTime
                         && ((t.Status == "POTVRDENA" && t.Vrijemeod > now)
                            || (t.Status == "ZAHTJEV" && t.Vrijemedo > now)))
                .ToListAsync();

            var idPreklapanja = preklapanja.Select(t => t.Idtermina).ToList();

            var clients = await ctx.Korisnik_rezervacija.Where(kr => kr.Korisnik.Uloga == "KORISNIK" && idPreklapanja.Contains(kr.idtermina))
                                                        .Select(kr => new { kr.idtermina, kr.Korisnik.Mail })
                                                        .ToListAsync();

            try
            {
                foreach (var t in preklapanja) t.Status = "OTKAZANA";
                await ctx.SaveChangesAsync();

                if (entry == null)
                {
                    entry = new Nedostupnitermin
                    {
                        Termin = new Termin { Status = "NEDOSTUPAN TERMIN" }
                    };

                    ctx.Nedostupnitermini.Add(entry);
                }

                entry.Opis = dto.Opis.Trim();
                entry.Termin.Idplovila = dto.Idplovila;
                entry.Termin.Vrijemeod = fromTime;
                entry.Termin.Vrijemedo = toTime;

                await ctx.SaveChangesAsync();
                await tx.CommitAsync();
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.ExclusionViolation })
            {
                return Conflict("Razdoblje se preklapa s drugim terminom plovila");
            }

            foreach (var id in idPreklapanja)
            {
                try
                {
                    //posalji mail za otkazivanje rezervacije
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Slanje obavijesti nije uspjelo za termin {Id}", id);
                }
            }

            return Ok(new { entry.Idtermina, OtkazaneRezervacije = idPreklapanja });
        }
    }
}
