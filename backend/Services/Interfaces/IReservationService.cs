using CharterBackend.Dtos;
using CharterBackend.Models;

namespace CharterBackend.Services.Interfaces
{
    public interface IReservationService
    {
        public Task<(bool success, string message)> MakeReservation(ReservationRequestDTO reservationRequest, Korisnik user);

        public Task<List<ReservationDTO>> GetAllReservations(int clientId);

        public Task<ReservationDTO> GetReservationById(int reservationId, string mail);

        public Task<(int statusCode, string message)> DeleteReservation(int reservationId, string mail);

        public Task<(bool success, string message)> EditReservation(EditReservationDTO editReservationDTO, int reservationId, string clientMail);

        public Task<(bool success, string message)> CheckPriceConditions(ReservationRequestDTO request);

        public Task<decimal> CalculatePrice(int vesselId, DateTime vrijemeOd, DateTime vrijemeDo, List<DodatnaOpremaDTO>? dodatnaOprema = null, List<int>? dodatneUsluge = null);
    }
}
