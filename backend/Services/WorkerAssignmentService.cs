using CharterBackend.Data;
using CharterBackend.Enums;
using CharterBackend.Models;
using CharterBackend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel;

namespace CharterBackend.Services
{
    public class WorkerAssignmentService : IWorkerAssignmentService
    {
        private readonly AppDbContext ctx;
        private readonly ILogger<WorkerAssignmentService> logger;

        //Pomoćna klasa koja prati koje dane radnik već ima zauzete
        private sealed class WorkerCalendar
        {
            public int Id { get; set; }
            public string Proffesion { get; set; }
            public HashSet<Tuple<DateOnly, DateOnly>> Days { get; set; }
            public int WorkingDaysSum { get; set; }
            public HashSet<int> ReservationsIds { get; set; }
            public Korisnik worker;
            public WorkerCalendar(int id, string proffesion, Korisnik worker)
            {
                this.Id = id;
                Days = new HashSet<Tuple<DateOnly, DateOnly>>();
                ReservationsIds = new HashSet<int>();
                WorkingDaysSum = 0;
                Proffesion = proffesion;
                this.worker = worker;
            }
            public bool HasOverlappingReservations(DateOnly startingDate, DateOnly endingDate)
            {
                foreach(var days in Days)
                {
                    if (days.Item1 <= endingDate && days.Item2 >= startingDate) return true;
                }
                return false;
            }
            public bool AddReservation(int reservationId, DateOnly startDate, DateOnly endDate)
            {
                int days = endDate.DayNumber - startDate.DayNumber+1;
                if (!ReservationsIds.Add(reservationId)) return false;
                if (!Days.Add(new Tuple<DateOnly, DateOnly>(startDate, endDate))) return false;

                WorkingDaysSum+= days;
                return true;
            }
        }

        public WorkerAssignmentService(AppDbContext ctx, ILogger<WorkerAssignmentService> logger)
        {
            this.ctx = ctx;
            this.logger = logger;
        }

        public async Task<bool> TryConfirmReservation(int reservationId)
        {
            //Prvo nađemo rezervaciju u bazi
            var reservation = await ctx.Rezervacije.Include(r => r.Termin)
                                             .Include(r => r.Korisnici)
                                             .Include(r => r.DodatneUsluge)
                                                .ThenInclude(r => r.Usluga)
                                             .Where(r => r.Idtermina == reservationId)
                                             .FirstOrDefaultAsync();

            //Ako rezervacija ne postoji ili je već obrađena, odbacujemo
            if (reservation == null || reservation!.Termin.Status != ReservationStatus.ZAHTJEV.ToString()) return false;

            //Ako termin rezervacije je za više od dva tjedna, odbacujemo
            if(DateTime.Now.AddDays(14) < reservation.Termin.Vrijemeod) return false;

            //Nalazimo radnike koji nemaju rezervacije u to vrijeme
            var workers = await ctx.Korisnici.Include(k => k.Rezervacije)
                                                .ThenInclude(k => k.Termin)
                                             .Where(k => k.Uloga != WorkerProffesion.KORISNIK.ToString() && 
                                                         k.Uloga != WorkerProffesion.VODITELJ.ToString() && 
                                                         k.Uloga != WorkerProffesion.ADMINISTRATOR.ToString() &&
                                                        !k.Rezervacije.Any(r => r.Termin.Status == ReservationStatus.POTVRDENA.ToString() &&
                                                                               r.Termin.Vrijemeod < reservation!.Termin.Vrijemedo &&
                                                                               r.Termin.Vrijemedo > reservation!.Termin.Vrijemeod))
                                             .ToListAsync();

            //poredamo ih po vremenu što su odradili u zadnjih mjesec dana od rezervacije
            DateTime monthStart = reservation.Termin.Vrijemeod.Date.AddMonths(-1);

            DateTime monthEnd = reservation.Termin.Vrijemeod.Date;

            workers = workers.OrderBy(k =>{
                                  HashSet<DateTime> workedDays = new HashSet<DateTime>();

                                  foreach (var r in k.Rezervacije.Where(r =>
                                                    (r.Termin.Status == ReservationStatus.POTVRDENA.ToString() ||
                                                     r.Termin.Status == ReservationStatus.ZAVRSENA.ToString()) &&
                                                    r.Termin.Vrijemeod < monthEnd &&
                                                    r.Termin.Vrijemedo >= monthStart))
                                  {
                                           DateTime start = r.Termin.Vrijemeod.Date < monthStart
                                                    ? monthStart
                                                    : r.Termin.Vrijemeod.Date;

                                           DateTime end = r.Termin.Vrijemedo.Date >= monthEnd
                                                   ? monthEnd.AddDays(-1)
                                                   : r.Termin.Vrijemedo.Date;

                                           for (DateTime date = start; date <= end; date = date.AddDays(1))
                                           {
                                                workedDays.Add(date);
                                           }
                                  }

                                 return workedDays.Count;
                                })
                                .ThenBy(k => k.Idkorisnika).ToList();


            //dodijelimo rezervaciji radnike
            bool canConfirm = true;
            HashSet<Korisnik> foundWorkers = new HashSet<Korisnik>();
            foreach(var services in reservation.DodatneUsluge.Select(u => u.Usluga.PotrebnaSpecijalnost).Distinct())
            {
                var requiredWorker = services;
                bool found = false;

                if (requiredWorker == null) continue;

                foreach(var worker in workers)
                {
                    if(worker.Uloga == requiredWorker)
                    {
                        foundWorkers.Add(worker);
                        found = true; 
                        break;
                    }
                }

                if (!found)
                {
                    canConfirm = false;
                    break;
                }
            }

            //spremimo zapis u bazu
            if (canConfirm)
            {
                foreach (Korisnik korisnik in foundWorkers)
                {
                    reservation.Korisnici.Add(korisnik);
                }
                reservation.Termin.Status = ReservationStatus.POTVRDENA.ToString();

                try
                {
                    await ctx.SaveChangesAsync();
                }
                catch (Exception)
                {
                    return false;
                }
            }

            return canConfirm;
        }

        public async Task ConfirmMultipleReservations(int days)
        {
            //Dohvaćamo sve nepotvrđene rezervacije napravljene u zadanom periodu od sad
            var reservations = await ctx.Rezervacije.Include(r => r.Termin)
                                             .Include(r => r.DodatneUsluge)
                                                .ThenInclude(r => r.Usluga)
                                             .Include(r => r.Korisnici)
                                             .Where(r => r.Termin.Status == ReservationStatus.ZAHTJEV.ToString() &&
                                                         r.Termin.Vrijemeod >= DateTime.Today && r.Termin.Vrijemeod <= DateTime.Today.AddDays(days))
                                             .OrderBy(r => r.Datumkreiranja)
                                             .ThenBy(r => r.Termin.Idtermina)
                                             .ToListAsync();

            //Izvuci sve radnike iz baze
            var borderDate = DateTime.Now.AddMonths(-1);
            var workers = await ctx.Korisnici.Include(k => k.Rezervacije
                                                                .Where(r => r.Termin.Vrijemedo >= borderDate &&
                                                                            (r.Termin.Status == ReservationStatus.POTVRDENA.ToString() ||
                                                                             r.Termin.Status == ReservationStatus.ZAVRSENA.ToString())))
                                                .ThenInclude(k => k.Termin)
                                             .Where(k => k.Uloga != WorkerProffesion.ADMINISTRATOR.ToString() &&
                                                         k.Uloga != WorkerProffesion.KORISNIK.ToString() &&
                                                         k.Uloga != WorkerProffesion.VODITELJ.ToString())
                                             .ToListAsync();

            //Stvaramo List s kalendarima radnika
            //strukture pomaže prilikom određivanja koji radnik će raditi na kojoj rezervaciji
            List<WorkerCalendar> calendars = new List<WorkerCalendar>();
            foreach(var worker in workers)
            {
                WorkerCalendar calendar = new WorkerCalendar(worker.Idkorisnika, worker.Uloga, worker);
                foreach(var res in worker.Rezervacije)
                {
                    var startDate = (res.Termin.Vrijemeod > borderDate) ? res.Termin.Vrijemeod : borderDate;
                    calendar.AddReservation(res.Idtermina, DateOnly.FromDateTime(startDate), DateOnly.FromDateTime(res.Termin.Vrijemedo));
                }
                calendars.Add(calendar);
            }
            calendars = calendars.OrderBy(c => c.WorkingDaysSum).ThenBy(c => c.Id).ToList();

            //Iteriramo po rezervacijama koje trebaju potvrdu i za svaku pronalazimo radnika s najmanje sati koji je slobodan
            //ako rezervacija ima za sve potrebne usluge dodijeljene radnike, potvrđuje se
            //radnicima se u kalendaru povežava broj sati i dodijeljuje se nova rezervacija

            bool found = false, foundAll = true;
            string requiredWorker;
            Dictionary<int, WorkerCalendar> foundWorkers = new Dictionary<int, WorkerCalendar>();
            foreach(var reservation in reservations)
            {
               foundAll = true;
               foreach(var service in reservation.DodatneUsluge.Select(u => u.Usluga.PotrebnaSpecijalnost).Distinct())
               {
                    found = false;
                    requiredWorker = service!;
                    if (requiredWorker == null) continue;

                    foreach(var worker in calendars)
                    {
                        if(worker.Proffesion == requiredWorker &&
                            !worker.HasOverlappingReservations(DateOnly.FromDateTime(reservation.Termin.Vrijemeod),
                                                               DateOnly.FromDateTime(reservation.Termin.Vrijemedo))){

                            found = true;
                            foundWorkers.TryAdd(worker.Id, worker);
                            break;
                        }
                    }
                    if (!found)
                    {
                        foundAll = false;
                        break;
                    }
               }
                if (foundAll)
                {
                    foreach(var worker in foundWorkers.Values)
                    {
                        reservation.Korisnici.Add(worker.worker);
                        worker.AddReservation(reservation.Idtermina, DateOnly.FromDateTime(reservation.Termin.Vrijemeod), DateOnly.FromDateTime(reservation.Termin.Vrijemedo));
                    }
                    calendars = calendars.OrderBy(c => c.WorkingDaysSum).ThenBy(c => c.Id).ToList();
                    reservation.Termin.Status = ReservationStatus.POTVRDENA.ToString();
                }
                foundWorkers.Clear();
            }
            try
            {
                await ctx.SaveChangesAsync();
            }
            catch (Exception ex){
                logger.LogError(ex, "Greška prilikom automatke skupne rezervacije");
            }
        }

        public async Task<bool> RemoveWorkersFromReservation(int reservationId)
        {
            var reservation = await ctx.Rezervacije.Include(r => r.Korisnici)
                                        .Where(r => r.Idtermina == reservationId)
                                        .FirstOrDefaultAsync();

            if(reservation == null)
            {
                Console.WriteLine("Nije pronađena rezervacija");
                return false;
            }

            var workers = reservation!.Korisnici.Where(k => k.Uloga != WorkerProffesion.KORISNIK.ToString()).ToList();

            foreach (var worker in workers)
            {
                reservation.Korisnici.Remove(worker);
            }

            try
            {
                await ctx.SaveChangesAsync();
            }
            catch (Exception)
            {
                Console.WriteLine("Pogreška prilikom uklanjanja radnika s rezervacije");
                return false;
            }
            return true;
        }

        private async Task<List<Rezervacija>> FindOverlappingReservations(Rezervacija reservation)
        {
            var reservations = await ctx.Rezervacije.Include(r => r.Termin)
                                              .Include(r => r.Korisnici)
                                              .Where(r => r.Termin.Status == "POTVRDENA" &&
                                                            r.Termin.Vrijemeod < reservation.Termin.Vrijemedo &&
                                                            r.Termin.Vrijemedo > reservation.Termin.Vrijemeod)
                                              .ToListAsync();

            return reservations;
        }
    }
}