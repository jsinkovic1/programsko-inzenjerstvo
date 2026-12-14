using CharterBackend.Data;
using CharterBackend.Dtos;
using CharterBackend.Enums;
using CharterBackend.Mappers;
using CharterBackend.Models;
using CharterBackend.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Runtime.CompilerServices;

namespace CharterBackend.Services
{
    public class ReservationService : IReservationService
    {
        private readonly AppDbContext ctx;
        private readonly IEmailService emailService;
        public ReservationService(AppDbContext ctx, IEmailService emailService) 
        { 
            this.ctx = ctx;
            this.emailService = emailService;
        }

        private async Task<(bool success, string message)> CheckReservationConditions(ReservationRequestDTO reservationRequest, int userid, Plovilo? plovilo)
        {
            if (reservationRequest == null)
            {
                return (false, "ReservationRequest nije definiran");
            }

            if (reservationRequest.Brojosoba <= 0 || reservationRequest.Vrijemeod >= reservationRequest.Vrijemedo)
            {
                return (false, "Neispravni podaci u zahtjevu rezervacije");
            }

            if (!await ctx.Korisnici.Where(k => k.Idkorisnika == userid).AnyAsync())
            {
                return (false, "Ne postoji korisnik u bazi");
            }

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
            for (int i = 0; reservationRequest.Dodatnaoprema != null && i < reservationRequest.Dodatnaoprema.Count; i++)
            {
                if (reservationRequest.Dodatnaoprema[i].kolicinaopreme == null || reservationRequest.Dodatnaoprema[i].kolicinaopreme < 0)
                { 
                    return (false, "Nije dozvoljena negativna ili nedefinirana količina dodatne opreme"); 
                }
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

        public async Task<(bool success, string message)> MakeReservation(ReservationRequestDTO reservationRequest, Korisnik user)
        {
            var vessel = await ctx.Plovila.Where(p => p.Idplovila == reservationRequest.Idplovila).FirstOrDefaultAsync();
            
            var reservationConditions = await CheckReservationConditions(reservationRequest, user.Idkorisnika, vessel);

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

            newRezervacija.Korisnici = new List<Korisnik> { user };
          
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
            catch (Exception ex)
            {
                return (false, "Dogodila se greška prilikom stvaranja rezervacije:" + "\n" + ex.ToString());
            }

            _ = emailService.SendReservationMadeEmail(user, vessel!.Nazivplovila, DateOnly.FromDateTime(reservationRequest.Vrijemeod));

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
                                                                   .Where(r => r.Termin.Status != ReservationStatus.OTKAZANA.ToString() && 
                                                                                r.Korisnici.Any(k => k.Idkorisnika == clientId))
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

        public async Task<ReservationDTO> GetReservationById(int reservationId)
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
                                                                   .Where(r => r.Idtermina == reservationId && 
                                                                               r.Termin.Status != ReservationStatus.OTKAZANA.ToString())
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

        public async Task<bool> DeleteReservation(int reservationId)
        {
            var reservation = await ctx.Termini.Where(t => t.Idtermina == reservationId).FirstOrDefaultAsync();

            if (reservation == null) return false;

            reservation.Status = ReservationStatus.OTKAZANA.ToString();

            try
            {
                await ctx.SaveChangesAsync();
            }catch(Exception){
                return false;
            }

            return true;
        }

        public async Task<(bool success, string message)> EditReservation(EditReservationDTO editReservationDTO, int reservationId)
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

            if (editReservationDTO.Dodatnaoprema == null) reservation.DodatnaOprema.Clear();
            else
            {
                List<Imadodatnuopremu> equipment;
                var equipmentIds = editReservationDTO.Dodatnaoprema.Select(o => o.idopreme);

                var oprema = await ctx.Oprema
                    .Where(o => equipmentIds.Contains(o.Idopreme)).ToListAsync();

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

            if (editReservationDTO.DodatneUsluge == null) reservation.DodatneUsluge.Clear();
            else
            {
                var usluge = await ctx.Usluge
                    .Where(u => editReservationDTO.DodatneUsluge.Contains(u.Idusluge)).ToListAsync();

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

            reservation.Iznos = await CalculatePrice(reservation.Termin.Idplovila, reservation.Termin.Vrijemeod, reservation.Termin.Vrijemedo, editReservationDTO.Dodatnaoprema, editReservationDTO.DodatneUsluge);

            try
            {
                await ctx.SaveChangesAsync();
            } catch(Exception ex)
            {
                return (false, "Dogodila se greška prilikom izmjene rezervacije:" + "\n" + ex.ToString());
            }

            _ = emailService.SendReservationEditedEmail(reservation.Korisnici.Where(k => k.Uloga == "KORISNIK").First(),
                                                    reservation.Termin.Plovilo.Nazivplovila,
                                                    DateOnly.FromDateTime(reservation.Termin.Vrijemeod));

            return (true, "Rezervacija uspješno izmjenjena");
        }
    }
}
