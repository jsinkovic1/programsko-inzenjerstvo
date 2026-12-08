using CharterBackend.Dtos;
using CharterBackend.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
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
        [HttpPost()]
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
    }
}
