using CharterBackend.Dtos;

namespace CharterBackend.Services.Interfaces
{
    public interface IReservationService
    {
        public Task<(bool success, string message)> MakeReservation(ReservationRequestDTO reservationRequest, int userId);
    }
}
