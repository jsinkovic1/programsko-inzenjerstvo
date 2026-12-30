using CharterBackend.Data;
using CharterBackend.Dtos;
using CharterBackend.Services;
using CharterBackend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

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

        [Authorize(Roles ="KORISNIK")]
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
                return NotFound("Rezervacija ne postoji");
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
    }
}
