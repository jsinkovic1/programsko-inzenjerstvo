using CharterBackend.Dtos;
using CharterBackend.Models;

namespace CharterBackend.Mappers
{
    public static class UslugeMapper
    {
        public static UslugaDTO ToUslugaDTO(this Usluga usluga)
        {
            return new UslugaDTO
            {
                Idusluge = usluga.Idusluge,
                Cijenausluge = usluga.Cijenausluge,
                Nazivusluge = usluga.Nazivusluge,
                PotrebnaSpecijalnost = usluga.PotrebnaSpecijalnost
            };
        }

        public static UslugaDTO ToUslugaDTO(this Imadodatneusluge imadodatneusluge)
        {
            return new UslugaDTO
            {
                Idusluge = imadodatneusluge.idusluge,
                Cijenausluge = imadodatneusluge.cijenadodatneusluge,
                Nazivusluge = imadodatneusluge.Usluga.Nazivusluge,
                PotrebnaSpecijalnost = imadodatneusluge.Usluga.PotrebnaSpecijalnost
            };
        }
    }
}
