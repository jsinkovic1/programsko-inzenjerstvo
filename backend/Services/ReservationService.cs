using CharterBackend.Data;
using CharterBackend.Dtos;
using CharterBackend.Enums;
using CharterBackend.Mappers;
using CharterBackend.Models;
using CharterBackend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace CharterBackend.Services
{
    public class ReservationService : IReservationService
    {
        private readonly AppDbContext ctx;
        public ReservationService(AppDbContext ctx) 
        { 
            this.ctx = ctx;
        }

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
                if (reservationRequest.Dodatnaoprema[i].kolicinaopreme == null || reservationRequest.Dodatnaoprema[i].kolicinaopreme < 0)
                {
                    return (false, "Nije dozvoljena negativna ili nedefinirana količina dodatne opreme");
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
                if (reservationRequest.Dodatnaoprema[i].kolicinaopreme == null || reservationRequest.Dodatnaoprema[i].kolicinaopreme < 0)
                { 
                    return (false, "Nije dozvoljena negativna ili nedefinirana količina dodatne opreme"); 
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

        private async Task<decimal> CalculatePrice(ReservationRequestDTO reservationRequestDTO, List<Imadodatneusluge>? dodatneusluge = null, List<Imadodatnuopremu>? dodatnaoprema = null)
        {
            decimal price = 0;
            decimal dailyVesselPrice = await ctx.Plovila.Where(p => p.Idplovila == reservationRequestDTO.Idplovila).
                                                       Select(p => p.Dnevnacijenanajma).
                                                       FirstOrDefaultAsync();

            int days = (reservationRequestDTO.Vrijemedo - reservationRequestDTO.Vrijemeod).Days;
            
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
                    price += o.cijenadodatneopreme*o.kolicinaopreme;
                }
            }

            return price + dailyVesselPrice * (days + 1);
        }

        public async Task<decimal> CalculatePrice(int vesselId, DateTime vrijemeOd, DateTime vrijemeDo, List<DodatnaOpremaDTO>? dodatnaOprema = null, List<int>? dodatneUsluge = null)
        {
            decimal price = 0;
            decimal dailyVesselPrice = await ctx.Plovila.Where(p => p.Idplovila == vesselId)
                                                        .Select(p => p.Dnevnacijenanajma)
                                                        .FirstOrDefaultAsync();

            int days = (vrijemeDo - vrijemeOd).Days;

            if (dodatnaOprema != null)
            {
                var opremaIds = dodatnaOprema.Select(o => o.idopreme).ToList();

                var opremaIzBaze = await ctx.Oprema
                    .Where(o => opremaIds.Contains(o.Idopreme))
                    .ToListAsync();

                var opremaDictionary = dodatnaOprema.ToDictionary(o => o.idopreme);

                price += opremaIzBaze.Sum(o =>
                    o.Cijenanajma * opremaDictionary[o.Idopreme].kolicinaopreme!.Value);
            }

            if (dodatneUsluge != null)
            {
                price += await ctx.Usluge.Where(u => dodatneUsluge.Contains(u.Idusluge))
                                         .Select(u => u.Cijenausluge)
                                         .SumAsync();
            }

            return price + dailyVesselPrice * (days + 1);
        }

        public async Task<(bool success, string message)> MakeReservation(ReservationRequestDTO reservationRequest, int userid)
        {
            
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

        public async Task<bool> DeleteReservation(int reservationId, string mail)
        {
            var reservation = await ctx.Termini.Include(t => t.Rezervacija)
                                                .ThenInclude(t => t.Korisnici)
                                                .Where(t => t.Idtermina == reservationId).FirstOrDefaultAsync();

            if (reservation == null) return false;

            if(mail == null || !reservation.Rezervacija!.Korisnici.Any(k => k.Uloga == "KORISNIK" && k.Mail == mail))
            {
                return false;
            }

            if(reservation.Status.ToString() == ReservationStatus.ZAVRSENA.ToString() ||
                reservation.Status.ToString() == ReservationStatus.OTKAZANA.ToString()) return false;

            if(DateTime.Now.AddHours(24) >= reservation.Vrijemeod) return false;

            reservation.Status = ReservationStatus.OTKAZANA.ToString();

            try
            {
                await ctx.SaveChangesAsync();
            }catch(Exception){
                return false;
            }

            return true;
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

            if (reservation.Termin.Status == ReservationStatus.OTKAZANA.ToString() ||
                reservation.Termin.Status == ReservationStatus.ZAVRSENA.ToString()) return (false, "Otkazane ili završene rezervacije se ne mogu mijenjati");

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
            if (editReservationDTO.Vrijemeod != null) newVrijemeOd = editReservationDTO.Vrijemeod.Value;
            else newVrijemeOd = reservation.Termin.Vrijemeod;

            if(editReservationDTO.Vrijemedo != null) newVrijemeDo = editReservationDTO.Vrijemedo.Value;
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
                    List<Imadodatnuopremu> equipment;
                    var equipmentIds = editReservationDTO.Dodatnaoprema.Select(o => o.idopreme);

                    var oprema = await ctx.Oprema
                        .Where(o => equipmentIds.Contains(o.Idopreme)).ToListAsync();

                    if (oprema.Count != equipmentIds.Distinct().Count()) return (false, "Jedna ili više odabranih stavki ne postoji");

                    equipment = editReservationDTO.Dodatnaoprema.Join(
                        oprema,
                        d => d.idopreme,
                        o => o.Idopreme,
                        (d, o) => new Imadodatnuopremu
                        {
                            idopreme = d.idopreme,
                            kolicinaopreme = d.kolicinaopreme!.Value,
                            cijenadodatneopreme = o.Cijenanajma,
                            Rezervacija = reservation
                        }).ToList();
                    reservation.DodatnaOprema = equipment;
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

            try
            {
                await ctx.SaveChangesAsync();
            } catch(Exception ex)
            {
                return (false, "Dogodila se greška prilikom izmjene rezervacije:" + "\n" + ex.ToString());
            }

            return (true, "Rezervacija uspješno izmjenjena");
        }
    }
}
