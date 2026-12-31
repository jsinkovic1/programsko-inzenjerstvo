using CharterBackend.Data;
using CharterBackend.Dtos;
using CharterBackend.Enums;
using CharterBackend.Mappers;
using CharterBackend.Models;
using CharterBackend.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CharterBackend.Services
{
    public class ReservationService : IReservationService
    {
        private readonly AppDbContext ctx;
        private readonly IWorkerAssignmentService workerAssignmentService;

        private static readonly string[] UlogeDjelatnika = { WorkerProffesion.SKIPER.ToString(), WorkerProffesion.MEHANIČAR.ToString(), WorkerProffesion.KUHAR.ToString(), WorkerProffesion.ČISTAČ.ToString() };

        public ReservationService(AppDbContext ctx, IWorkerAssignmentService workerAssignmentService) 
        { 
            this.ctx = ctx;
            this.workerAssignmentService = workerAssignmentService;
        }

        // Plovilo se preuzima u 10:00 prvog dana najma, a vraća do 20:00 zadnjeg dana
        public static DateTime FiksnoPreuzimanje(DateTime datum) => new(DateOnly.FromDateTime(datum), new TimeOnly(10, 0, 0));
        public static DateTime FiksniPovrat(DateTime datum) => new(DateOnly.FromDateTime(datum), new TimeOnly(20, 0, 0));

        private async Task<(bool success, string message)> CheckReservationConditions(ReservationRequestDTO reservationRequest, int userid)
        {
            if (reservationRequest == null)
            {
                return (false, "ReservationRequest nije definiran");
            }

            if (reservationRequest.Brojosoba <= 0 || reservationRequest.Vrijemeod >= reservationRequest.Vrijemedo)
            {
                return (false, "Neispravni podaci u zahtjevu rezervacije");
            }

            if(reservationRequest.Vrijemeod < DateTime.Now)
            {
                return (false, "Nije moguće stvoriti rezervaciju u terminu koji je već prošao");
            }

            if (!await ctx.Korisnici.Where(k => k.Idkorisnika == userid).AnyAsync())
            {
                return (false, "Ne postoji korisnik u bazi");
            }

            var plovilo = await ctx.Plovila.Where(p => p.Idplovila == reservationRequest.Idplovila).FirstOrDefaultAsync();

            if (plovilo == null)
            {
                return (false, "Ne postoji plovilo u bazi");
            }

            if (plovilo.Kapacitet < reservationRequest.Brojosoba)
            {
                return (false, "Broj osoba prelazi kapacitet broda");
            }

            if (await ctx.Plovila.Include(p => p.Termini).
                           Where(p => p.Idplovila == reservationRequest.Idplovila).
                           Where(p => p.Termini.Any(t =>
                                        t.Vrijemeod < reservationRequest.Vrijemedo &&
                                        t.Vrijemedo > reservationRequest.Vrijemeod &&
                                        t.Status != ReservationStatus.OTKAZANA.ToString()))
                           .AnyAsync())
            {
                return (false, "Plovilo ima preklapajuće termine");
            }

            for(int i = 0; reservationRequest.Dodatnaoprema != null && i<reservationRequest.Dodatnaoprema.Count; i++)
            {
                if (reservationRequest.Dodatnaoprema[i].kolicinaopreme == null || reservationRequest.Dodatnaoprema[i].kolicinaopreme <= 0)
                {
                    return (false, "Količina dodatne opreme mora biti veća od 0");
                }
            }

            if (reservationRequest.Dodatnaoprema != null &&
                reservationRequest.Dodatnaoprema
                    .Select(o => o.idopreme)
                    .Distinct()
                    .Count() != reservationRequest.Dodatnaoprema.Count)
            {
                return (false, "Ista oprema ne može biti navedena više puta");
            }

            return (true, "Rezervacija se može napraviti");
        }

        private (bool success, string message) CheckEditConditions(EditReservationDTO reservationRequest, int reservationid)
        {
            if(reservationRequest == null)
            {
                return (false, "ReservationRequest nije definiran");
            }
            if(reservationRequest.Brojosoba != null && reservationRequest.Brojosoba <= 0)
            {
                return (false, "Neispravni podaci u zahtjevu rezervacije");
            }
            if(reservationRequest.Vrijemedo < reservationRequest.Vrijemeod)
            {
                return (false, "Neispravni podaci u zahtjevu rezervacije");
            }
            if(reservationRequest.Vrijemeod != null && reservationRequest.Vrijemeod < DateTime.Now)
            {
                return (false, "Nije moguće stvoriti rezervaciju u terminu koji je već prošao");
            }
            for (int i = 0; reservationRequest.Dodatnaoprema != null && i < reservationRequest.Dodatnaoprema.Count; i++)
            {
                if (reservationRequest.Dodatnaoprema[i].kolicinaopreme == null || reservationRequest.Dodatnaoprema[i].kolicinaopreme <= 0)
                { 
                    return (false, "Količina dodatne opreme mora biti veća od 0"); 
                }
            }

            if (reservationRequest.Dodatnaoprema != null &&
                reservationRequest.Dodatnaoprema
                    .Select(o => o.idopreme)
                    .Distinct()
                    .Count() != reservationRequest.Dodatnaoprema.Count)
            {
                return (false, "Ista oprema ne može biti navedena više puta");
            }

            return (true, "Rezervacija se može napraviti");
        }

        // Dan najma je započeto 24-satno razdoblje: zaokruženo naviše, najmanje 1 dan
        private static int BrojDanaNajma(DateTime vrijemeOd, DateTime vrijemeDo)
        {
            long ticks = (vrijemeDo - vrijemeOd).Ticks;
            long dani = (ticks + TimeSpan.TicksPerDay - 1) / TimeSpan.TicksPerDay;
            return (int)Math.Max(1, dani);
        }

        private async Task<decimal> CalculatePrice(ReservationRequestDTO reservationRequestDTO, List<Imadodatneusluge>? dodatneusluge = null, List<Imadodatnuopremu>? dodatnaoprema = null)
        {
            decimal price = 0;
            decimal dailyVesselPrice = await ctx.Plovila.Where(p => p.Idplovila == reservationRequestDTO.Idplovila).
                                                       Select(p => p.Dnevnacijenanajma).
                                                       FirstOrDefaultAsync();

            int days = BrojDanaNajma(reservationRequestDTO.Vrijemeod, reservationRequestDTO.Vrijemedo);
            
            if(dodatneusluge != null)
            {
                foreach(var  d in dodatneusluge)
                {
                    price += d.cijenadodatneusluge;
                }
            }
            if(dodatnaoprema != null)
            {
                foreach(var o  in dodatnaoprema)
                {
                    price += o.cijenadodatneopreme * o.kolicinaopreme * days;
                }
            }

            return price + dailyVesselPrice * days;
        }

        public async Task<(bool success, string message)> CheckPriceConditions(ReservationRequestDTO request)
        {
            if (request == null)
            {
                return (false, "ReservationRequest nije definiran");
            }

            if (request.Vrijemeod >= request.Vrijemedo)
            {
                return (false, "Vrijeme povrata mora biti nakon vremena preuzimanja");
            }

            if (!await ctx.Plovila.AnyAsync(p => p.Idplovila == request.Idplovila))
            {
                return (false, "Ne postoji plovilo u bazi");
            }

            if (request.Dodatnaoprema != null)
            {
                if (request.Dodatnaoprema.Any(o => o.kolicinaopreme == null || o.kolicinaopreme <= 0))
                {
                    return (false, "Količina dodatne opreme mora biti veća od 0");
                }

                var equipmentIds = request.Dodatnaoprema.Select(o => o.idopreme).ToList();
                if (equipmentIds.Distinct().Count() != equipmentIds.Count)
                {
                    return (false, "Ista oprema ne može biti navedena više puta");
                }

                if (await ctx.Oprema.CountAsync(o => equipmentIds.Contains(o.Idopreme)) != equipmentIds.Count)
                {
                    return (false, "Jedna ili više odabranih stavki ne postoji");
                }
            }

            if (request.DodatneUsluge != null)
            {
                var serviceIds = request.DodatneUsluge.Distinct().ToList();
                if (await ctx.Usluge.CountAsync(u => serviceIds.Contains(u.Idusluge)) != serviceIds.Count)
                {
                    return (false, "Jedna ili više odabranih usluga ne postoji");
                }
            }

            return (true, "Cijena se može izračunati");
        }

        public async Task<decimal> CalculatePrice(int vesselId, DateTime vrijemeOd, DateTime vrijemeDo, List<DodatnaOpremaDTO>? dodatnaOprema = null, List<int>? dodatneUsluge = null)
        {
            decimal price = 0;
            decimal dailyVesselPrice = await ctx.Plovila.Where(p => p.Idplovila == vesselId)
                                                        .Select(p => p.Dnevnacijenanajma)
                                                        .FirstOrDefaultAsync();

            int days = BrojDanaNajma(vrijemeOd, vrijemeDo);

            if (dodatnaOprema != null)
            {
                var opremaIds = dodatnaOprema.Select(o => o.idopreme).ToList();

                var opremaIzBaze = await ctx.Oprema
                    .Where(o => opremaIds.Contains(o.Idopreme))
                    .ToListAsync();

                var opremaDictionary = dodatnaOprema.ToDictionary(o => o.idopreme);

                price += opremaIzBaze.Sum(o =>
                    o.Cijenanajma * opremaDictionary[o.Idopreme].kolicinaopreme!.Value * days);
            }

            if (dodatneUsluge != null)
            {
                price += await ctx.Usluge.Where(u => dodatneUsluge.Contains(u.Idusluge))
                                         .Select(u => u.Cijenausluge)
                                         .SumAsync();
            }

            return price + dailyVesselPrice * days;
        }

        public async Task<(bool success, string message)> MakeReservation(ReservationRequestDTO reservationRequest, int userid)
        {
            if (reservationRequest == null) return (false, "ReservationRequest nije definiran");

            // Provjere, izračun iznosa i upis koriste ista, fiksna vremena
            reservationRequest.Vrijemeod = FiksnoPreuzimanje(reservationRequest.Vrijemeod);
            reservationRequest.Vrijemedo = FiksniPovrat(reservationRequest.Vrijemedo);

            var reservationConditions = await CheckReservationConditions(reservationRequest, userid);

            if (!reservationConditions.success)
            {
                return (false, "Rezervacija ne zadovoljava uvjete: " + reservationConditions.message);
            }

            var newRezervacija = new Rezervacija()
            {
                Poslanaobavijest = false,
                Brojosoba = reservationRequest.Brojosoba,
                Datumkreiranja = DateOnly.FromDateTime(DateTime.Today),
            };

            List<Imadodatnuopremu> equipment = new List<Imadodatnuopremu>();
            if (reservationRequest.Dodatnaoprema != null)
            {
                var equipmentIds = reservationRequest.Dodatnaoprema.Select(o => o.idopreme);

                var oprema = await ctx.Oprema
                    .Where(o => equipmentIds.Contains(o.Idopreme)).ToListAsync();

                if (oprema.Count != equipmentIds.Distinct().Count()) return (false, "Jedna ili više odabranih stavki ne postoji");

                equipment = reservationRequest.Dodatnaoprema.Join(
                    oprema,
                    d => d.idopreme,
                    o => o.Idopreme,
                    (d, o) => new Imadodatnuopremu
                    {
                        idopreme = d.idopreme,
                        kolicinaopreme = d.kolicinaopreme!.Value,
                        cijenadodatneopreme = o.Cijenanajma,
                        Rezervacija = newRezervacija
                    }).ToList();

                newRezervacija.DodatnaOprema = equipment;
            }

            List<Imadodatneusluge> services = new List<Imadodatneusluge>();
            if(reservationRequest.DodatneUsluge != null)
            {
                var usluge = await ctx.Usluge
                    .Where(u => reservationRequest.DodatneUsluge.Contains(u.Idusluge)).ToListAsync();

                if(usluge.Count != reservationRequest.DodatneUsluge.Distinct().Count())
                {
                    return (false, "Jedna ili više odabranih usluga ne postoji");
                }

                services = reservationRequest.DodatneUsluge.Join(
                    usluge,
                    id => id,
                    u => u.Idusluge,
                    (id, u) => new Imadodatneusluge
                    {
                        idusluge = id,
                        cijenadodatneusluge = u.Cijenausluge,
                        Rezervacija = newRezervacija
                    }).ToList();
                newRezervacija.DodatneUsluge = services;
            }

            decimal price = await CalculatePrice(reservationRequest, services, equipment);
            newRezervacija.Iznos = price;

            var korisnik = await ctx.Korisnici.Where(k => k.Idkorisnika == userid).FirstOrDefaultAsync();
            newRezervacija.Korisnici = new List<Korisnik> { korisnik! };
          
            var newTermin = new Termin
            {
                Idplovila = reservationRequest.Idplovila,
                Vrijemeod = reservationRequest.Vrijemeod,
                Vrijemedo = reservationRequest.Vrijemedo,
                Status = ReservationStatus.ZAHTJEV.ToString(),
                Rezervacija = newRezervacija
            };

            try
            {
                await ctx.Termini.AddAsync(newTermin);
                await ctx.SaveChangesAsync();
            }
            catch (Exception)
            {
                return (false, "Dogodila se greška prilikom stvaranja rezervacije");
            }

            bool assignWorker = await workerAssignmentService.TryConfirmReservation(newTermin.Idtermina);
            if (assignWorker)
            {
                Console.WriteLine("Radnici uspješno dodijeljeni");
            }

            return (true, "Rezervacija uspješno stvorena");
        }

        public async Task<List<ReservationDTO>> GetAllReservations(int clientId)
        {
            List<ReservationDTO> reservations;
            try
            {
                reservations = await ctx.Rezervacije.Include(r => r.Termin)
                                                                        .ThenInclude(t => t.Plovilo)
                                                                            .ThenInclude(p => p.Luka)
                                                                   .Include(r => r.DodatnaOprema)
                                                                        .ThenInclude(o => o.Oprema)
                                                                   .Include(u => u.DodatneUsluge)
                                                                        .ThenInclude(u => u.Usluga)
                                                                   .Include(r => r.Korisnici)
                                                                   .Where(r => r.Korisnici.Any(k => k.Idkorisnika == clientId))
                                                                   .Select(r => r.ToReservationDTO())
                                                                   .ToListAsync();
            }
            catch (Exception)
            {
                Console.WriteLine("Došlo je do pogreške prilikom spajanja na bazu");
                return null;
            }
            return reservations;

        }

        public async Task<ReservationDTO> GetReservationById(int reservationId, string mail)
        {
            ReservationDTO? reservation;
            try
            {
                reservation = await ctx.Rezervacije.Include(r => r.Termin)
                                                                        .ThenInclude(t => t.Plovilo)
                                                                            .ThenInclude(p => p.Luka)
                                                                   .Include(r => r.DodatnaOprema)
                                                                        .ThenInclude(o => o.Oprema)
                                                                   .Include(u => u.DodatneUsluge)
                                                                        .ThenInclude(u => u.Usluga)
                                                                   .Include(k => k.Korisnici)
                                                                   .Where(r => r.Idtermina == reservationId 
                                                                            && r.Korisnici.Any(k => k.Mail == mail))
                                                                   .Select(r => r.ToReservationDTO())
                                                                   .FirstOrDefaultAsync();
            }
            catch (Exception)
            {
                Console.WriteLine("Došlo je do pogreške prilikom spajanja na bazu");
                return null;
            }
            return reservation!;
        }

        public async Task<(int statusCode, string message)> DeleteReservation(int reservationId, string mail)
        {
            var reservation = await ctx.Termini.Include(t => t.Rezervacija)
                                                .ThenInclude(t => t.Korisnici)
                                                .Where(t => t.Idtermina == reservationId).FirstOrDefaultAsync();

            // Nepostojeća, tuđa rezervacija i razdoblje nedostupnosti daju isti odgovor,
            // da klijent ne može saznati postoji li tuđa rezervacija
            if (reservation == null || reservation.Rezervacija == null || mail == null ||
                !reservation.Rezervacija.Korisnici.Any(k => k.Uloga == "KORISNIK" && k.Mail == mail))
            {
                return (StatusCodes.Status404NotFound, "Rezervacija ne postoji");
            }

            if(reservation.Status == ReservationStatus.ZAVRSENA.ToString() ||
                reservation.Status == ReservationStatus.OTKAZANA.ToString())
            {
                return (StatusCodes.Status400BadRequest, "Otkazane ili završene rezervacije se ne mogu otkazati");
            }

            if(DateTime.Now.AddHours(24) >= reservation.Vrijemeod)
            {
                return (StatusCodes.Status400BadRequest, "Rezervaciju je moguće otkazati najkasnije 24 sata prije početka najma");
            }

            bool success = await workerAssignmentService.RemoveWorkersFromReservation(reservationId);
            if (!success) return (StatusCodes.Status500InternalServerError, "Došlo je do greške prilikom otkazivanja rezervacije");

            reservation.Status = ReservationStatus.OTKAZANA.ToString();

            try
            {
                await ctx.SaveChangesAsync();
            }catch(Exception){
                return (StatusCodes.Status500InternalServerError, "Došlo je do greške prilikom otkazivanja rezervacije");
            }

            return (StatusCodes.Status200OK, "Rezervacija je otkazana");
        }

        public async Task<(bool success, string message)> EditReservation(EditReservationDTO editReservationDTO, int reservationId, string clientMail)
        {
            var reservationConditions = CheckEditConditions(editReservationDTO, reservationId);

            if (!reservationConditions.success)
            {
                return (false, "Rezervacija ne zadovoljava uvjete: " + reservationConditions.message);
            }

            Rezervacija? reservation = await ctx.Rezervacije.Include(r => r.Termin)
                                                        .ThenInclude(t => t.Plovilo)
                                                    .Include(r => r.DodatnaOprema)
                                                        .ThenInclude(o => o.Oprema)
                                                    .Include(u => u.DodatneUsluge)
                                                         .ThenInclude(u => u.Usluga)
                                                    .Include(k => k.Korisnici)
                                                     .Where(r => r.Idtermina == reservationId)
                                                     .FirstOrDefaultAsync();

            if (reservation == null) return (false, "Ne postoji tražena rezervacija u sustavu");
            if(clientMail == null || !reservation.Korisnici.Any(k => k.Uloga == "KORISNIK" && k.Mail == clientMail))
            {
                return (false, "Korisnik je nepostojeći ili nije on stvorio rezervaciju");
            }

            if (reservation.Termin.Status != ReservationStatus.ZAHTJEV.ToString())
                return (false, "Moguće je mijenjati samo rezervacije u statusu ZAHTJEV");

            if (DateTime.Now.AddHours(24) >= reservation.Termin.Vrijemeod) return (false, "Istekao je rok za mijenjanje rezervacije");

            if (editReservationDTO.Brojosoba != null)
            {
                if (editReservationDTO.Brojosoba > reservation.Termin.Plovilo.Kapacitet)
                {
                    return (false, "Broj osoba prelazi kapacitet");
                }
                else
                {
                    reservation.Brojosoba = editReservationDTO.Brojosoba!.Value;
                }
            }

            DateTime newVrijemeOd, newVrijemeDo;
            if (editReservationDTO.Vrijemeod != null) newVrijemeOd = FiksnoPreuzimanje(editReservationDTO.Vrijemeod.Value);
            else newVrijemeOd = reservation.Termin.Vrijemeod;

            if (editReservationDTO.Vrijemedo != null) newVrijemeDo = FiksniPovrat(editReservationDTO.Vrijemedo.Value);
            else newVrijemeDo = reservation.Termin.Vrijemedo;

            if (newVrijemeDo <= newVrijemeOd) return (false, "Plovilo ima neispravne termine");

            if (await ctx.Plovila.Include(p => p.Termini).
                           Where(p => p.Idplovila == reservation.Termin.Idplovila).
                           Where(p => p.Termini.Any(t =>
                                        t.Vrijemeod < newVrijemeDo &&
                                        t.Vrijemedo > newVrijemeOd &&
                                        t.Idtermina != reservationId &&
                                        t.Status != ReservationStatus.OTKAZANA.ToString()))
                           .AnyAsync())
            {
                return (false, "Plovilo ima preklapajuće termine");
            }

            reservation.Termin.Vrijemeod = newVrijemeOd;
            reservation.Termin.Vrijemedo = newVrijemeDo;

            if (editReservationDTO.Dodatnaoprema != null)
            {
                if (editReservationDTO.Dodatnaoprema.Count == 0) reservation.DodatnaOprema.Clear();
                else
                {
                    var requested = editReservationDTO.Dodatnaoprema.ToDictionary(o => o.idopreme);

                    var oprema = await ctx.Oprema
                        .Where(o => requested.Keys.Contains(o.Idopreme)).ToListAsync();

                    if (oprema.Count != requested.Count) return (false, "Jedna ili više odabranih stavki ne postoji");

                    // Postojeće stavke se ažuriraju na mjestu: nova instanca s istim ključem
                    // (idtermina, idopreme) ne može se pratiti uz staru u istom kontekstu
                    foreach (var removed in reservation.DodatnaOprema.Where(d => !requested.ContainsKey(d.idopreme)).ToList())
                    {
                        reservation.DodatnaOprema.Remove(removed);
                    }

                    foreach (var o in oprema)
                    {
                        int quantity = requested[o.Idopreme].kolicinaopreme!.Value;
                        var existing = reservation.DodatnaOprema.FirstOrDefault(d => d.idopreme == o.Idopreme);
                        if (existing != null)
                        {
                            existing.kolicinaopreme = quantity;
                            existing.cijenadodatneopreme = o.Cijenanajma;
                        }
                        else
                        {
                            reservation.DodatnaOprema.Add(new Imadodatnuopremu
                            {
                                idopreme = o.Idopreme,
                                kolicinaopreme = quantity,
                                cijenadodatneopreme = o.Cijenanajma,
                                Oprema = o,
                                Rezervacija = reservation
                            });
                        }
                    }
                }
            }

            if (editReservationDTO.DodatneUsluge != null)
            {
                if (editReservationDTO.DodatneUsluge.Count == 0) reservation.DodatneUsluge.Clear();
                else
                {
                    var usluge = await ctx.Usluge
                        .Where(u => editReservationDTO.DodatneUsluge.Contains(u.Idusluge)).ToListAsync();

                    if (usluge.Count != editReservationDTO.DodatneUsluge.Distinct().Count())
                    {
                        return (false, "Jedna ili više odabranih usluga ne postoji");
                    }

                    var services = editReservationDTO.DodatneUsluge.Join(
                        usluge,
                        id => id,
                        u => u.Idusluge,
                        (id, u) => new Imadodatneusluge
                        {
                            idusluge = id,
                            cijenadodatneusluge = u.Cijenausluge,
                            Rezervacija = reservation
                        }).ToList();
                    reservation.DodatneUsluge = services;
                }
            }

            reservation.Iznos = await CalculatePrice(reservation.Termin.Idplovila, reservation.Termin.Vrijemeod, reservation.Termin.Vrijemedo, 
            reservation.DodatnaOprema.Select(d => d.ToDodatnaOpremaDTO()).ToList(), reservation.DodatneUsluge.Select(u => u.idusluge).ToList());

            bool requiresReconfirmation = editReservationDTO.Vrijemedo != null ||
                                          editReservationDTO.Vrijemeod != null ||
                                          editReservationDTO.DodatneUsluge != null;

            if (requiresReconfirmation) reservation.Termin.Status = ReservationStatus.ZAHTJEV.ToString();

            try
            {
                await ctx.SaveChangesAsync();
            } catch(Exception)
            {
                return (false, "Dogodila se greška prilikom izmjene rezervacije");
            }

            bool success = true;
            if(requiresReconfirmation)
            {
                bool removed = await workerAssignmentService.RemoveWorkersFromReservation(reservationId);
                if (removed)
                {
                    success = await workerAssignmentService.TryConfirmReservation(reservationId);
                }
                else success = false;
            }

            if (!success) return (true, "Rezervacija je uspješno izmjenjena ali nije potvrđena");
            else return (true, "Rezervacija je uspješno izmjenjena i potvrđena");

            //Algoritam trenutno svaku kod svake izmjene vremena ili statusa rezervacije mijenja status u zahtjev
            // i pokušava ponovnu potvrdu
            //Otvara se prostor za stvaranje algoritma koji bi pokrio više slučajeva i zadržao iste radnike na rezervaciji
            //ukoliko su slobodni - workerassignmentservice.RecalculateReservation(...){...?}
        }

        private IQueryable<Rezervacija> SaDetaljima() => ctx.Rezervacije.Include(r => r.Termin).ThenInclude(t => t.Plovilo).ThenInclude(p => p.Luka)
                                                                        .Include(r => r.DodatnaOprema).ThenInclude(o => o.Oprema)
                                                                        .Include(r => r.DodatneUsluge).ThenInclude(u => u.Usluga)
                                                                        .Include(r => r.Korisnici);

        public async Task<List<ReservationDTO>> DohvatiSve(string? status, int? idPlovila, DateTime? fromDate, DateTime? toDate)
        {
            var query = SaDetaljima();

            if (!string.IsNullOrEmpty(status)) query = query.Where(r => r.Termin.Status == status);
            if (idPlovila.HasValue) query = query.Where(r => r.Termin.Idplovila == idPlovila);
            if (fromDate.HasValue) query = query.Where(r => r.Termin.Vrijemedo > fromDate);
            if (toDate.HasValue) query = query.Where(r => r.Termin.Vrijemeod < toDate);

            return await query.Select(r => r.ToReservationDTO()).ToListAsync();
        }

        public Task<ReservationDTO?> DohvatiPoId(int id) => SaDetaljima().Where(r => r.Idtermina == id)
                                                                         .Select(r => (ReservationDTO?)r.ToReservationDTO())
                                                                         .FirstOrDefaultAsync();

        public async Task<Rezultat> PromijeniStatus(int id, string noviStatus)
        {
            var promijenjeno = await ctx.Termini.Where(t => t.Idtermina == id && t.Rezervacija != null && t.Status == ReservationStatus.ZAHTJEV.ToString())
                                                .ExecuteUpdateAsync(s => s.SetProperty(t => t.Status, noviStatus));

            if (promijenjeno == 1) return new(Ishod.Uspjeh);

            if (!await ctx.Rezervacije.AnyAsync(r => r.Idtermina == id))
                return new(Ishod.NijePronadeno, "Rezervacija nije pronađena");

            return new(Ishod.Neispravno, "Rezervacija nema status ZAHTJEV");
        }

        public async Task<(Rezultat Rezultat, List<Preklapanje> Preklapanja)> DodajDjelatnika(int id, int idKorisnika)
        {
            var termin = await DohvatiTermin(id);
            var provjera = ProvjeriTermin(termin);
            if (provjera.Ishod != Ishod.Uspjeh) return (provjera, new());

            var korisnik = await ctx.Korisnici.FindAsync(idKorisnika);
            if (korisnik == null) return (new(Ishod.NijePronadeno, "Korisnik nije pronađen"), new());
            if (!korisnik.Aktivan || !UlogeDjelatnika.Contains(korisnik.Uloga))
                return (new(Ishod.Neispravno, "Korisnik nije aktivan djelatnik"), new());

            if (!await ctx.Korisnik_rezervacija.AnyAsync(kr => kr.idtermina == id && kr.idkorisnika == idKorisnika))
            {
                ctx.Korisnik_rezervacija.Add(new Korisnik_rezervacija { idtermina = id, idkorisnika = idKorisnika });
                await ctx.SaveChangesAsync();
            }

            var preklapanja = await ctx.Korisnik_rezervacija
                .Where(kr => kr.idkorisnika == idKorisnika
                          && kr.idtermina != id
                          && kr.Rezervacija.Termin.Status != ReservationStatus.OTKAZANA.ToString()
                          && kr.Rezervacija.Termin.Vrijemeod < termin!.Vrijemedo
                          && kr.Rezervacija.Termin.Vrijemedo > termin.Vrijemeod)
                .Select(kr => new Preklapanje(
                    kr.idtermina,
                    kr.Rezervacija.Termin.Idplovila,
                    kr.Rezervacija.Termin.Vrijemeod,
                    kr.Rezervacija.Termin.Vrijemedo))
                .ToListAsync();

            return (new(Ishod.Uspjeh), preklapanja);
        }

        public async Task<Rezultat> UkloniDjelatnika(int id, int idKorisnika)
        {
            var provjera = ProvjeriTermin(await DohvatiTermin(id));
            if (provjera.Ishod != Ishod.Uspjeh) return provjera;

            var veza = await ctx.Korisnik_rezervacija
                .FirstOrDefaultAsync(kr => kr.idtermina == id
                                        && kr.idkorisnika == idKorisnika
                                        && UlogeDjelatnika.Contains(kr.Korisnik.Uloga));
            if (veza == null) return new(Ishod.NijePronadeno, "Djelatnik nije dodijeljen ovoj rezervaciji");

            ctx.Korisnik_rezervacija.Remove(veza);
            await ctx.SaveChangesAsync();

            return new(Ishod.Uspjeh);
        }

        private Task<Termin?> DohvatiTermin(int id) => ctx.Rezervacije.Where(r => r.Idtermina == id)
                                                                      .Select(r => (Termin?)r.Termin)
                                                                      .FirstOrDefaultAsync();

        private static Rezultat ProvjeriTermin(Termin? termin)
        {
            if (termin == null) return new(Ishod.NijePronadeno, "Rezervacija nije pronađena");

            var sada = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Europe/Zagreb");
            var dopusteno = termin.Status == ReservationStatus.ZAHTJEV.ToString() || (termin.Status == ReservationStatus.POTVRDENA.ToString() && termin.Vrijemedo > sada);

            return dopusteno ? new(Ishod.Uspjeh) : new(Ishod.Neispravno, "Djelatnici se mogu mijenjati samo na zahtjevu ili potvrđenoj rezervaciji");
        }
    }
}
