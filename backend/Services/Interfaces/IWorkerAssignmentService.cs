namespace CharterBackend.Services.Interfaces
{
    public interface IWorkerAssignmentService
    {
        public Task<bool> TryConfirmReservation(int reservationId);
        public Task ConfirmMultipleReservations(int days);
        public Task<bool> RemoveWorkersFromReservation(int reservationId);
    }
}
