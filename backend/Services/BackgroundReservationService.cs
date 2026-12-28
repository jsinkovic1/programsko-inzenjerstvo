using CharterBackend.Services.Interfaces;

namespace CharterBackend.Services
{
    public class BackgroundReservationService : BackgroundService
    {
        private readonly ILogger<BackgroundReservationService> logger;
        private readonly IServiceScopeFactory scopeFactory;
        public BackgroundReservationService(ILogger<BackgroundReservationService> logger, IServiceScopeFactory serviceScopeFactory) 
        {
            this.logger = logger;
            this.scopeFactory = serviceScopeFactory;
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested){
                var CurrentTime = DateTime.Now;
                var NextMonth = CurrentTime.AddMonths(1);
                var NextTime = new DateTime(new DateOnly(NextMonth.Year, NextMonth.Month, 1), new TimeOnly(6, 0, 0));
                var waitingPeriod = NextTime - CurrentTime;

                await Task.Delay(waitingPeriod, stoppingToken);

                using var scope = scopeFactory.CreateScope();
                var assignmentService = scope.ServiceProvider.GetRequiredService<IWorkerAssignmentService>();
                try
                {
                    await assignmentService.ConfirmMultipleReservations(31);
                } catch (Exception ex)
                {
                    logger.LogError(ex, "Greška kod automatske dodjele radnika");
                }
            }
        }
    }
}
