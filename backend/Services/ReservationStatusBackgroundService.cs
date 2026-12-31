using CharterBackend.Data;
using CharterBackend.Enums;
using Microsoft.EntityFrameworkCore;

namespace CharterBackend.Services
{
    public class ReservationStatusBackgroundService : BackgroundService
    {
        private readonly ILogger<ReservationStatusBackgroundService> logger;
        private readonly IServiceScopeFactory serviceScopeFactory;
        
        public ReservationStatusBackgroundService(ILogger<ReservationStatusBackgroundService> logger, IServiceScopeFactory serviceScopeFactory)
        {
            this.logger = logger;
            this.serviceScopeFactory = serviceScopeFactory;
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var timeNow = DateTime.Now;
                var DateTomorrow = DateTime.Now.Date.AddDays(1);

                var waiting = DateTomorrow - timeNow;

                await Task.Delay(waiting, stoppingToken);

                using var scope = serviceScopeFactory.CreateScope();
                var ctx = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var reservations = await ctx.Termini.Where(t => t.Vrijemedo < DateTime.Now &&
                                                                (t.Status == ReservationStatus.ZAHTJEV.ToString() ||
                                                                 t.Status == ReservationStatus.POTVRDENA.ToString()))
                                                    .ToListAsync();

                foreach ( var reservation in reservations)
                {
                    if(reservation.Status == ReservationStatus.ZAHTJEV.ToString())
                    {
                        reservation.Status = ReservationStatus.OTKAZANA.ToString();
                    }
                    else
                    {
                        reservation.Status = ReservationStatus.ZAVRSENA.ToString();
                    }
                }

                try
                {
                    await ctx.SaveChangesAsync();
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Došlo je do pogreške prilikom mijenjanja statusa rezervacije u background servisu");
                }
            }
        }
    }
}
