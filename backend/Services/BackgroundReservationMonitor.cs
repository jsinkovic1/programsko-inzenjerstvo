using CharterBackend.Data;
using CharterBackend.Enums;
using CharterBackend.Models;
using CharterBackend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CharterBackend.Services
{
    public class BackgroundReservationMonitor : BackgroundService
    {
        private readonly IServiceScopeFactory scopeFactory;
        private readonly ILogger<BackgroundReservationMonitor> logger;
        public BackgroundReservationMonitor(IServiceScopeFactory scopeFactory, ILogger<BackgroundReservationMonitor> logger)
        {
            this.scopeFactory = scopeFactory;
            this.logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var timeNow = DateTime.Now;
                var nextTime = timeNow.Date.AddHours(8);

                if (timeNow >= nextTime)
                {
                    nextTime = nextTime.AddDays(1);
                }

                var waitingPeriod = nextTime - timeNow;

                await Task.Delay(waitingPeriod, stoppingToken);

                // Neuhvaćena iznimka u pozadinskom servisu zaustavlja cijelu aplikaciju,
                // zato se greška samo zapisuje, a servis čeka idući dan
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var ctx = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var workerAssignmentService = scope.ServiceProvider.GetRequiredService<IWorkerAssignmentService>();

                    var reservations = await ctx.Termini.Where(r => DateTime.Now.Date.AddDays(14) >= r.Vrijemeod.Date &&
                                                              r.Vrijemeod >= DateTime.Now &&
                                                              r.Status == ReservationStatus.ZAHTJEV.ToString()).ToListAsync(stoppingToken);

                    List<Termin> criticalReservations = new List<Termin>();
                    bool success;

                    foreach( var reservation in reservations)
                    {
                        success = await workerAssignmentService.TryConfirmReservation(reservation.Idtermina);
                        if(!success && DateTime.Now.Date.AddDays(5) > reservation.Vrijemeod.Date) criticalReservations.Add(reservation);
                    }

                    //Ostatak logike koji će obavijestiti admina da postoje nepotvrđene rezervacije koje su za manje od 5 dana
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogError(ex, "Greška prilikom automatske potvrde rezervacija");
                }
            }
        }
    }
}
