using CharterBackend.Dtos;
using CharterBackend.Models;

namespace CharterBackend.Services.Interfaces
{
    public interface IReservationService
    {
        public Task<(bool success, string message)> MakeReservation(ReservationRequestDTO reservationRequest, int userId);

        public Task<List<ReservationDTO>> GetAllReservations(int clientId);

        public Task<ReservationDTO> GetReservationById(int reservationId, string mail);

        public Task<bool> DeleteReservation(int reservationId, string mail);

        public Task<(bool success, string message)> EditReservation(EditReservationDTO editReservationDTO, int reservationId, string clientMail);

        public Task<decimal> CalculatePrice(int vesselId, DateTime vrijemeOd, DateTime vrijemeDo, List<DodatnaOpremaDTO>? dodatnaOprema = null, List<int>? dodatneUsluge = null);
    }
}
