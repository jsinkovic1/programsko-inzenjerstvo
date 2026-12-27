using CharterBackend.Data;
using CharterBackend.Dtos;
using CharterBackend.Mappers;
using CharterBackend.Models;
using FuzzySharp;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.EntityFrameworkCore;
using System;
using System.Data.Common;

namespace CharterBackend.Controllers
{
	[ApiController]
	[Route("api/[controller]")]
	public class PloviloController : ControllerBase
	{
		private readonly AppDbContext ctx;
        private readonly IWebHostEnvironment _env;

        public PloviloController(AppDbContext ctx, IWebHostEnvironment env)
		{
			this.ctx = ctx;
            this._env = env;
		}

        private string WebRoot => _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");

        private string GetUploadDir()
        {
            var dir = Path.Combine(WebRoot, "uploads", "plovila");
            Directory.CreateDirectory(dir);
            return dir;
        }

        public record PagedResult(List<PloviloDTO> Vessels, int TotalPages);

        [HttpGet()]
		public async Task<ActionResult<PagedResult>> GetVesselsByPage([FromQuery] int pageNumber = 1, [FromQuery] int vesselsPerPage = 10)
		{
            if (pageNumber <= 0 || vesselsPerPage <= 0)
            {
                return BadRequest("Neispravni parametri");
            }

            vesselsPerPage = Math.Min(vesselsPerPage, 100);

            List<PloviloDTO> vessels;

			try
			{
                var totalVessels = await ctx.Plovila.CountAsync();
                var totalPages = Math.Max(1, (int)Math.Ceiling((double)totalVessels / vesselsPerPage));

                if (pageNumber > totalPages)
                {
                    return BadRequest("Broj stranice izvan raspona");
                }

				vessels = await ctx.Plovila.OrderBy(p => p.Nazivplovila)
                                           .ThenBy(v => v.Idplovila)
                                           .Skip((pageNumber - 1) * vesselsPerPage)
                                           .Take(vesselsPerPage)
                                           .Include(p => p.Oprema)
                                           .Include(p => p.Fotografije)
                                           .Select(v => v.ToPloviloDTO())
                                           .ToListAsync();
                
                return Ok(new PagedResult(vessels, totalPages));
			}
            catch (DbException ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do greške prilikom dohvaćanja podataka");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do neočekivane greške na serveru");
            }

		}

		[HttpGet("{id:int}")]
		public async Task<IActionResult> Get(int id)
		{
			PloviloDTO? vessel;
			try
			{
				vessel = await ctx.Plovila.Where(p => p.Idplovila == id)
										  .Include(p => p.Oprema)
										  .Include(p => p.Fotografije)
										  .Select(p => p.ToPloviloDTO())
                                          .FirstOrDefaultAsync();
			}
            catch (DbException ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do greške prilikom dohvaćanja podataka");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do neočekivane greške na serveru");
            }

			if (vessel == null) return NotFound("Plovilo nije pronađeno");

            return Ok(vessel);
        }

		[HttpGet("search")]
		public async Task<ActionResult<PagedResult>> SearchForVesselName([FromQuery] string name, [FromQuery] int pageNumber = 1, [FromQuery] int vesselsPerPage = 10)
		{
            if (pageNumber <= 0 || vesselsPerPage <= 0)
            {
                return BadRequest("Neispravni parametri");
            }

            vesselsPerPage = Math.Min(vesselsPerPage, 100);

            List<PloviloDTO> vessels;

            try
            {
                var allVessels = await ctx.Plovila.Select(p => new { p.Idplovila, p.Nazivplovila })
                                                  .ToListAsync();

                var includedVessels = allVessels.Where(v => Fuzz.WeightedRatio(v.Nazivplovila, name, FuzzySharp.PreProcess.PreprocessMode.Full) >= 70)
                                                .OrderBy(v => v.Nazivplovila)
                                                .ToList();

                var totalVessels = includedVessels.Count();
                var totalPages = Math.Max(1, (int)Math.Ceiling((double)totalVessels / vesselsPerPage));

                if (pageNumber > totalPages)
                {
                    return BadRequest("Broj stranice izvan raspona");
                }

                var vesselIds = includedVessels.Skip((pageNumber - 1) * vesselsPerPage)
                                               .Take(vesselsPerPage)
                                               .Select(v => v.Idplovila)
                                               .ToList();

                vessels = await ctx.Plovila.Where(p => vesselIds.Contains(p.Idplovila))
                                           .OrderBy(p => p.Nazivplovila)
                                           .ThenBy(v => v.Idplovila)
                                           .Include(p => p.Oprema)
                                           .Include(p => p.Fotografije)
                                           .Select(p => p.ToPloviloDTO())
                                           .ToListAsync();

                return Ok(new PagedResult(vessels, totalPages));
            }
            catch (DbException ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do greške prilikom dohvaćanja podataka");
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do neočekivane greške na serveru");
            }
        }
		
		[HttpGet("tipplovila")]
		public async Task<IActionResult> GetAllVesselType()
		{
			var vesselTypes = await ctx.Tipplovila.Select(t => new {t.Idtipaplovila, t.Nazivtipaplovila}).ToListAsync();
			return Ok(vesselTypes);
		}

        [HttpGet("proizvodac")]
        public async Task<IActionResult> GetAllVesselManufacturers()
        {
            var manufacturers = await ctx.Proizvodaci.Select(p => new { p.Idproizvodaca, p.Nazivproizvodaca }).ToListAsync();
            return Ok(manufacturers);
        }

        [HttpGet("{id:int}/nedostupan")]
        public async Task<IActionResult> GetUnavailablePeriod(int id)
        {
            try
            {
                var periods = await ctx.Termini.Where(t => t.Idplovila == id && t.Status != "OTKAZANA"
                                                            && (DateOnly.FromDateTime(t.Vrijemeod) >= DateOnly.FromDateTime(DateTime.Today) ||
                                                                DateOnly.FromDateTime(t.Vrijemedo) >= DateOnly.FromDateTime(DateTime.Today)))
                                               .Select(t => new
                                               {
                                                   VrijemeOd = DateOnly.FromDateTime(t.Vrijemeod),
                                                   VrijemeDo = DateOnly.FromDateTime(t.Vrijemedo)
                                               })
                                               .ToListAsync();
                return Ok(periods);
            } catch (Exception ex)
            {
                Console.WriteLine(ex.ToString());
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do greške prilikom dohvaćanja podataka");
            }

        }

        [Authorize(Roles = "ADMINISTRATOR")]
		[HttpPost]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(30_000_000)]
        public async Task<IActionResult> CreateVessel([FromForm] PloviloCreateDTO vesselDto)
		{
            if (vesselDto.Fotografije.Count == 0)
                return BadRequest("Barem jedna fotografija je obavezna.");
            if (vesselDto.GlavnaSlikaIndex < 0 || vesselDto.GlavnaSlikaIndex >= vesselDto.Fotografije.Count)
                return BadRequest("Neispravan index glavne slike.");

            var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".webp" };
            foreach (var f in vesselDto.Fotografije)
            {
                var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                if (!allowedExt.Contains(ext) || f.Length > 5_000_000)
                    return BadRequest("Neispravna slika. Dozvoljeni formati: .jpg, .jpeg, .png, .webp, max 5 MB.");
            }

            var opremaIds = vesselDto.Idopreme.Distinct().ToList();
			var oprema = await ctx.Oprema.Where(o => opremaIds.Contains(o.Idopreme)).ToListAsync();

			var vessel = new Plovilo
			{
				Nazivplovila = vesselDto.Nazivplovila,
				Godinaproizvodnje = vesselDto.Godinaproizvodnje,
				Kapacitet = vesselDto.Kapacitet,
				Brojkabina = vesselDto.Brojkabina,
				Brojlezajeva = vesselDto.Brojlezajeva,
				Model = vesselDto.Model,
				Dnevnacijenanajma = vesselDto.Dnevnacijenanajma,
				Idluke = vesselDto.Idluke,
				Idtipaplovila = vesselDto.Idtipaplovila,
				Idproizvodaca = vesselDto.Idproizvodaca,
				Oprema = oprema
			};

            try 
            {
                var dir = GetUploadDir();

			    for (int i = 0; i < vesselDto.Fotografije.Count(); i++)
			    {
				    var file = vesselDto.Fotografije[i];
				    var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

				    var name = $"{Guid.NewGuid()}{extension}";
				    await using var stream = System.IO.File.Create(Path.Combine(dir, name));
				    await file.CopyToAsync(stream);

				    vessel.Fotografije.Add(new Fotografija
				    {
					    Url = $"/uploads/plovila/{name}",
					    Glavnaslika = i == vesselDto.GlavnaSlikaIndex
				    });
                }

                ctx.Plovila.Add(vessel);
                await ctx.SaveChangesAsync();
            }
            catch (DbException ex)
            {
                foreach (var f in vessel.Fotografije)
                {
                    var path = Path.Combine(WebRoot, f.Url.TrimStart('/'));
                    if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                }

                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do greške prilikom dodavanja plovila");
            }
            catch (Exception ex)
            {
                foreach (var f in vessel.Fotografije)
                {
                    var path = Path.Combine(WebRoot, f.Url.TrimStart('/'));
                    if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                }

                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do neočekivane greške na serveru");
            }
			return CreatedAtAction(nameof(Get), new { id = vessel.Idplovila }, vessel.ToPloviloDTO());
        }

        [Authorize(Roles = "ADMINISTRATOR")]
        [HttpPut("{id:int}")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(30_000_000)]
        public async Task<IActionResult> UpdateVessel(int id, /*[FromForm]*/ [FromBody] PloviloUpdateDTO vesselDto)
        {
            var vessel = await ctx.Plovila
                .Include(v => v.Oprema)
                .Include(v => v.Fotografije)
                .FirstOrDefaultAsync(v => v.Idplovila == id);

            if (vessel == null) return NotFound("Plovilo nije pronađeno");

            var allowedExt = new[] { ".jpg", ".jpeg", ".png", ".webp" };

            foreach (var f in vesselDto.NoveSlike)
            {
                var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                if (!allowedExt.Contains(ext) || f.Length > 5_000_000)
                    return BadRequest("Neispravna slika. Dozvoljeni formati: .jpg, .jpeg, .png, .webp, max 5 MB.");
            }

            var fotografijeZaBrisanje = vessel.Fotografije.Where(f => vesselDto.ObrisiSlike.Contains(f.Idfotografije)).ToList();
            var fotografijePreostale = vessel.Fotografije.Except(fotografijeZaBrisanje).ToList();

            if (vesselDto.GlavnaSlikaId != null && vesselDto.GlavnaNovaIndex != null)
                return BadRequest("Navedi samo jednu glavnu sliku.");

            Fotografija? glavnaPostojecaFotografija = null;
            if (vesselDto.GlavnaSlikaId != null)
            {
                glavnaPostojecaFotografija = fotografijePreostale.FirstOrDefault(f => f.Idfotografije == vesselDto.GlavnaSlikaId);
                if (glavnaPostojecaFotografija == null)
                    return BadRequest("Glavna slika ne postoji ili je označena za brisanje.");
            }
            else if (vesselDto.GlavnaNovaIndex != null)
            {
                if (vesselDto.GlavnaNovaIndex < 0 || vesselDto.GlavnaNovaIndex >= vesselDto.NoveSlike.Count)
                    return BadRequest("Neispravan index glavne slike.");
            }
            else
            {
                glavnaPostojecaFotografija = fotografijePreostale.FirstOrDefault(f => f.Glavnaslika);
                if (glavnaPostojecaFotografija == null)
                    return BadRequest("Glavna slika mora biti navedena.");
            }

            var opremaIds = vesselDto.Idopreme.Distinct().ToList();
            var oprema = await ctx.Oprema.Where(o => opremaIds.Contains(o.Idopreme)).ToListAsync();

            vessel.Nazivplovila = vesselDto.Nazivplovila;
            vessel.Godinaproizvodnje = vesselDto.Godinaproizvodnje;
            vessel.Kapacitet = vesselDto.Kapacitet;
            vessel.Brojkabina = vesselDto.Brojkabina;
            vessel.Brojlezajeva = vesselDto.Brojlezajeva;
            vessel.Model = vesselDto.Model;
            vessel.Dnevnacijenanajma = vesselDto.Dnevnacijenanajma;
            vessel.Idluke = vesselDto.Idluke;
            vessel.Idtipaplovila = vesselDto.Idtipaplovila;
            vessel.Idproizvodaca = vesselDto.Idproizvodaca;

            // Oprema: ukloni suvišnu, dodaj novu
            var newIds = opremaIds.ToHashSet();
            foreach (var o in vessel.Oprema.Where(o => !newIds.Contains(o.Idopreme)).ToList())
                vessel.Oprema.Remove(o);

            var currentIds = vessel.Oprema.Select(o => o.Idopreme).ToHashSet();
            foreach (var o in oprema.Where(o => !currentIds.Contains(o.Idopreme)))
                vessel.Oprema.Add(o);

            // Fotografije označene za brisanje (datoteke se brišu nakon uspješnog spremanja)
            var putoviZaBrisanje = fotografijeZaBrisanje
                .Select(f => Path.Combine(WebRoot, f.Url.TrimStart('/')))
                .ToList();
            ctx.Fotografije.RemoveRange(fotografijeZaBrisanje);

            foreach (var f in fotografijePreostale) f.Glavnaslika = false;

            var noveDatoteke = new List<string>();

            try
            {
                var dir = GetUploadDir();

                for (int i = 0; i < vesselDto.NoveSlike.Count; i++)
                {
                    var file = vesselDto.NoveSlike[i];
                    var name = $"{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLowerInvariant()}";
                    var fullPath = Path.Combine(dir, name);
                    noveDatoteke.Add(fullPath);

                    await using (var stream = System.IO.File.Create(fullPath))
                        await file.CopyToAsync(stream);

                    vessel.Fotografije.Add(new Fotografija
                    {
                        Url = $"/uploads/plovila/{name}",
                        Glavnaslika = vesselDto.GlavnaNovaIndex == i
                    });
                }

                if (glavnaPostojecaFotografija != null) glavnaPostojecaFotografija.Glavnaslika = true;

                await ctx.SaveChangesAsync();
            }
            catch (DbException)
            {
                foreach (var p in noveDatoteke) if (System.IO.File.Exists(p)) System.IO.File.Delete(p);
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do greške prilikom ažuriranja plovila");
            }
            catch (Exception)
            {
                foreach (var p in noveDatoteke) if (System.IO.File.Exists(p)) System.IO.File.Delete(p);
                return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do neočekivane greške na serveru");
            }

            foreach (var p in putoviZaBrisanje)
                if (System.IO.File.Exists(p)) System.IO.File.Delete(p);

            return NoContent();
        }

        [Authorize(Roles = "ADMINISTRATOR")]
		[HttpDelete("{id:int}")]
		public async Task<IActionResult> DeleteVessel(int id)
		{
			var vessel = await ctx.Plovila
                                  .Include(p => p.Fotografije)
                                  .FirstOrDefaultAsync(p => p.Idplovila == id);

			if (vessel == null) return NotFound("Plovilo nije pronađeno");

			var hasReservations = await ctx.Termini.AnyAsync(t => t.Idplovila == id);
            if (hasReservations) return BadRequest("Plovilo ne može biti obrisano jer ima postojeće rezervacije");

            var paths = vessel.Fotografije
                .Select(f => Path.Combine(WebRoot, f.Url.TrimStart('/')))
                .ToList();
            ctx.Plovila.Remove(vessel);
            await ctx.SaveChangesAsync();
            foreach (var p in paths) if (System.IO.File.Exists(p)) System.IO.File.Delete(p);

			return NoContent();
		}
    }
}