using CharterBackend.Dtos;
using CharterBackend.Models;
using Microsoft.AspNetCore.Mvc;
using static CharterBackend.Services.ReservationService;

namespace CharterBackend.Services.Interfaces
{

    public enum Ishod { Uspjeh, NijePronadeno, Neispravno }

    public record Rezultat(Ishod Ishod, string? Poruka = null);

    public record Preklapanje(int IdTermina, int IdPlovila, DateTime VrijemeOd, DateTime VrijemeDo);

    public interface IReservationService
    {
        public Task<(bool success, string message)> MakeReservation(ReservationRequestDTO reservationRequest, int userId);

        public Task<List<ReservationDTO>> GetAllReservations(int clientId);

        public Task<ReservationDTO> GetReservationById(int reservationId, string mail);

        public Task<(int statusCode, string message)> DeleteReservation(int reservationId, string mail);

        public Task<(bool success, string message)> EditReservation(EditReservationDTO editReservationDTO, int reservationId, string clientMail);

        public Task<(bool success, string message)> CheckPriceConditions(ReservationRequestDTO request);

        public Task<decimal> CalculatePrice(int vesselId, DateTime vrijemeOd, DateTime vrijemeDo, List<DodatnaOpremaDTO>? dodatnaOprema = null, List<int>? dodatneUsluge = null);

        public Task<List<ReservationDTO>> DohvatiSve(string? status, int? idPlovila, DateTime? fromDate, DateTime? toDate);

        public Task<ReservationDTO?> DohvatiPoId(int id);

        public Task<Rezultat> PromijeniStatus(int id, string noviStatus);

        public Task<(Rezultat Rezultat, List<Preklapanje> Preklapanja)> DodajDjelatnika(int id, int idKorisnika);

        public Task<Rezultat> UkloniDjelatnika(int id, int idKorisnika);
    }
}
