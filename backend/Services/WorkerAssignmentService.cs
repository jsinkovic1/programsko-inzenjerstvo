using CharterBackend.Data;
using CharterBackend.Services.Interfaces;

namespace CharterBackend.Services
{
    public class WorkerAssignmentService: IWorkerAssignmentService
    {
        private readonly AppDbContext ctx;
        
        public WorkerAssignmentService(AppDbContext ctx)
        {
            this.ctx = ctx;
        }

        public async void AssignWorker(int reservationId)
        {
            
        }
    }
}
