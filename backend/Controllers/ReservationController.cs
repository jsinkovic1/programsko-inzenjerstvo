using CharterBackend.Data;
using CharterBackend.Dtos;
using CharterBackend.Enums;
using CharterBackend.Models;
using CharterBackend.Services;
using CharterBackend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using static CharterBackend.Services.ReservationService;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace CharterBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReservationController: ControllerBase
    {
        private readonly IReservationService reservationService;
        private readonly AppDbContext ctx;
        public ReservationController(IReservationService reservationService, AppDbContext appDbContext) 
        {
            this.reservationService = reservationService;
            this.ctx = appDbContext;
        }

        //[Authorize(Roles ="KORISNIK")]
        [HttpPost("makereservation")]
        public async Task<IActionResult> MakeReservation([FromBody] ReservationRequestDTO reservationRequest)
        {
            var mail = User.FindFirstValue(ClaimTypes.Email);
            var userid = await ctx.Korisnici.Where(k => k.Mail == mail).Select(k => k.Idkorisnika).FirstOrDefaultAsync();

            (bool success, string message) reservation = await reservationService.MakeReservation(reservationRequest, userid);

            if (reservation.success)
            {
                return Ok(reservation.message);
            }
            else
            {
                return BadRequest(reservation.message);
            }
        }

        [Authorize(Roles = "KORISNIK")]
        [HttpGet()]
        public async Task<IActionResult> GetAllReservations()
        {
            var mail = User.FindFirstValue(ClaimTypes.Email);
            var userid = await ctx.Korisnici.Where(k => k.Mail == mail).Select(k => k.Idkorisnika).FirstOrDefaultAsync();

            var reservations = await reservationService.GetAllReservations(userid);
            if(reservations == null)
            {
                return BadRequest();
            }
            else
            {
                return Ok(reservations);
            }
        }

        [Authorize(Roles = "KORISNIK")]
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetReservationById(int id)
        {
            string mail = User.FindFirstValue(ClaimTypes.Email)!;
            var reservation = await reservationService.GetReservationById(id, mail);
            if(reservation == null)
            {
                return BadRequest();
            }
            else
            {
                return Ok(reservation);
            }
        }

        [Authorize(Roles ="KORISNIK")]
        [HttpPost("calculateprice")]
        public async Task<IActionResult> CalculateReservationPrice([FromBody] ReservationRequestDTO reservation)
        {
            // Cijena se računa za ista fiksna vremena koja se spremaju pri izradi rezervacije
            reservation.Vrijemeod = ReservationService.FiksnoPreuzimanje(reservation.Vrijemeod);
            reservation.Vrijemedo = ReservationService.FiksniPovrat(reservation.Vrijemedo);

            var conditions = await reservationService.CheckPriceConditions(reservation);
            if (!conditions.success) return BadRequest(conditions.message);

            decimal price = await reservationService.CalculatePrice(reservation.Idplovila, reservation.Vrijemeod, reservation.Vrijemedo, 
                                                                    reservation.Dodatnaoprema, reservation.DodatneUsluge);

            return Ok(price);
        }

        [Authorize(Roles = "KORISNIK")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteReservation(int id)
        {
            string mail = User.FindFirstValue(ClaimTypes.Email)!;
            var result = await reservationService.DeleteReservation(id, mail);
            return StatusCode(result.statusCode, result.message);
        }

        [Authorize(Roles ="KORISNIK")]
        [HttpPut("editreservation/{id:int}")]
        public async Task<IActionResult> EditReservation(int id, [FromBody] EditReservationDTO editRequest)
        {
            string mail = User.FindFirstValue(ClaimTypes.Email)!;
            (bool success, string message) result = await reservationService.EditReservation(editRequest, id, mail);

            if (result.success) return Ok("Rezervacija uspješno izmjenjena");
            else return BadRequest(result.message);
        }

        //[Authorize(Roles = "ADMINISTRATOR")]
        [HttpGet("admin")]
        public async Task<IActionResult> GetReservationsAdmin([FromQuery] string? status, [FromQuery] int? idPlovila, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
            => Ok(await reservationService.DohvatiSve(status, idPlovila, fromDate, toDate));

        //[Authorize(Roles = "ADMINISTRATOR")]
        [HttpGet("admin/{id:int}")]
        public async Task<IActionResult> GetReservationByIdAdmin(int id)
        {
            var rezervacija = await reservationService.DohvatiPoId(id);
            return rezervacija == null ? NotFound("Rezervacija nije pronađena") : Ok(rezervacija);
        }

        //[Authorize(Roles = "ADMINISTRATOR")]
        [HttpPost("{id:int}/potvrda")]
        public async Task<IActionResult> ConfirmReservation(int id)
            => Odgovor(await reservationService.PromijeniStatus(id, ReservationStatus.POTVRDENA.ToString()));

        //[Authorize(Roles = "ADMINISTRATOR")]
        [HttpPost("{id:int}/odbijanje")]
        public async Task<IActionResult> DeclineReservation(int id)
            => Odgovor(await reservationService.PromijeniStatus(id, ReservationStatus.OTKAZANA.ToString()));

        //[Authorize(Roles = "ADMINISTRATOR")]
        [HttpPut("{id:int}/djelatnici/{idKorisnika:int}")]
        public async Task<IActionResult> AddEmployee(int id, int idKorisnika)
        {
            var (rezultat, preklapanja) = await reservationService.DodajDjelatnika(id, idKorisnika);
            return rezultat.Ishod == Ishod.Uspjeh ? Ok(new { preklapanja }) : Odgovor(rezultat);
        }

        //[Authorize(Roles = "ADMINISTRATOR")]
        [HttpDelete("{id:int}/djelatnici/{idKorisnika:int}")]
        public async Task<IActionResult> RemoveEmployee(int id, int idKorisnika)
            => Odgovor(await reservationService.UkloniDjelatnika(id, idKorisnika));

        private IActionResult Odgovor(Rezultat r) => r.Ishod switch
        {
            Ishod.Uspjeh => NoContent(),
            Ishod.NijePronadeno => NotFound(r.Poruka),
            _ => BadRequest(r.Poruka)
        };
    }
}
