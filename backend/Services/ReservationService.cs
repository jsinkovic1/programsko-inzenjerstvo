using CharterBackend.Data;
using CharterBackend.Dtos;
using CharterBackend.Enums;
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

        public async Task<(bool success, string message)> MakeReservation(ReservationRequestDTO reservationRequest, int userid)
        {
            if(reservationRequest == null)
            {
                return (false, "ReservationRequest nije definiran" );
            }

            if(reservationRequest.Brojosoba<=0 || reservationRequest.Vrijemeod >= reservationRequest.Vrijemedo)
            {
                return (false, "Neispravni podaci u zahtjevu rezervacije");
            }

            if(! await ctx.Korisnici.Where(k => k.Idkorisnika == userid).AnyAsync())
            {
                return (false, "Ne postoji korisnik u bazi");
            }

            if(! await ctx.Plovila.Where(p => p.Idplovila == reservationRequest.Idplovila).AnyAsync())
            {
                return (false, "Ne postoji plovilo u bazi");
            }

            if (await ctx.Plovila.Include(p => p.Termini).
                           Where(p => p.Idplovila == reservationRequest.Idplovila).
                           Where(p => p.Termini.Any(t =>
                                        t.Vrijemeod < reservationRequest.Vrijemedo &&
                                        t.Vrijemedo > reservationRequest.Vrijemeod))
                           .AnyAsync())
            {
                return (false, "Plvilo ima preklapajuće termine");
            }

            var newRezervacija = new Rezervacija()
            {
                Iznos = 0,
                Poslanaobavijest = false,
                Brojosoba = reservationRequest.Brojosoba,
                Datumkreiranja = DateOnly.FromDateTime(DateTime.Today)
            };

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

            }catch (Exception ex)
            {
                return(false, "Dogodila se greška prilikom stvaranja rezervacije:" + "\n" +  ex.ToString());
            }

            return (true, "Rezervacija uspješno stvorena");
        }

    }
}
