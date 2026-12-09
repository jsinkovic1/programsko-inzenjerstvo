using CharterBackend.Dtos;
using CharterBackend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace CharterBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReservationController: ControllerBase
    {
        private readonly IReservationService reservationService;
        public ReservationController(IReservationService reservationService) 
        {
            this.reservationService = reservationService;
        }

        //[Authorize(Roles ="KORISNIK")]
        [HttpPost("makereservation")]
        public async Task<IActionResult> MakeReservation([FromBody] ReservationRequestDTO reservationRequest)
        {
            var userid = reservationRequest.idKorisnika;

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

        [HttpGet()]
        public async Task<IActionResult> GetAllReservations()
        {
            var reservations = await reservationService.GetAllReservations(2);
            if(reservations == null)
            {
                return BadRequest();
            }
            else
            {
                return Ok(reservations);
            }
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetReservationById(int id)
        {
            var reservation = await reservationService.GetReservationById(id);
            if(reservation == null)
            {
                return BadRequest();
            }
            else
            {
                return Ok(reservation);
            }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteReservation(int id)
        {
            bool results = await reservationService.DeleteReservation(id);
            if(results) return Ok();
            else return StatusCode(StatusCodes.Status500InternalServerError, "Došlo je do greške prilikom brisanja rezervacije");
        }
    }
}
