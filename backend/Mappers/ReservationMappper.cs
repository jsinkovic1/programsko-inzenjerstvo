using CharterBackend.Dtos;
using CharterBackend.Models;

namespace CharterBackend.Mappers
{
    public static class ReservationMappper
    {
        public static ReservationDTO ToReservationDTO(this Rezervacija rezervacija)
        {
            List<DodatnaOpremaDTO> dodatnaOprema = rezervacija.DodatnaOprema.Select(d => d.ToDodatnaOpremaDTO()).ToList();
            List<UslugaDTO> dodatnaUsluge = rezervacija.DodatneUsluge.Select(u => u.ToUslugaDTO()).ToList();
            return new ReservationDTO
            {
                Idtermina = rezervacija.Idtermina,
                Vrijemeod = rezervacija.Termin.Vrijemeod,
                Vrijemedo = rezervacija.Termin.Vrijemedo,
                Brojosoba = rezervacija.Brojosoba,
                Status = rezervacija.Termin.Status,
                Iznos = rezervacija.Iznos,
                Idplovila = rezervacija.Termin.Plovilo.Idplovila,
                Nazivplovila = rezervacija.Termin.Plovilo.Nazivplovila,
                Idluke = rezervacija.Termin.Plovilo.Luka.Idluke,
                Nazivluke = rezervacija.Termin.Plovilo.Luka.Nazivluke,
                DodatnaOprema = dodatnaOprema,
                DodatneUsluge = dodatnaUsluge
            };
        }
    }
}
