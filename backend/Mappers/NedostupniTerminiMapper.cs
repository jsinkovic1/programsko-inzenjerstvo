using CharterBackend.Dtos;
using CharterBackend.Models;
using System.Runtime.CompilerServices;

namespace CharterBackend.Mappers
{
    public static class NedostupniTerminiMapper
    {
        public static NedostupniTerminiDTO ToNedostupniTerminiDTO(this Nedostupnitermin nedostupniTermin)
        {
            return new NedostupniTerminiDTO
            {
                IdTermina = nedostupniTermin.Idtermina,
                VrijemeOd = nedostupniTermin.Termin.Vrijemeod,
                VrijemeDo = nedostupniTermin.Termin.Vrijemedo,
                Idplovila = nedostupniTermin.Termin.Idplovila,
                Status = nedostupniTermin.Termin.Status,
                Opis = nedostupniTermin.Opis
            };
        }
    }
}
