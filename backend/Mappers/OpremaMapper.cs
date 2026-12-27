using CharterBackend.Dtos;
using CharterBackend.Models;
using System.Reflection.Metadata.Ecma335;

namespace CharterBackend.Mappers
{
    public static class OpremaMapper
    {
        public static DodatnaOpremaDTO ToDodatnaOpremaDTO(this Imadodatnuopremu imadodatnuopremu)
        {
            return new DodatnaOpremaDTO
            {
                idopreme = imadodatnuopremu.idopreme,
                Nazivopreme = imadodatnuopremu.Oprema.Nazivopreme,
                idtermina = imadodatnuopremu.idtermina,
                cijenadodatneopreme = imadodatnuopremu.cijenadodatneopreme,
                kolicinaopreme = imadodatnuopremu.kolicinaopreme
            };
        }

        public static DodatnaOpremaDTO ToDodatnaOpremaDTO(this Oprema oprema)
        {
            return new DodatnaOpremaDTO
            {
                idopreme = oprema.Idopreme,
                Nazivopreme = oprema.Nazivopreme,
                cijenadodatneopreme = oprema.Cijenanajma,
            };
        }

        public static OpremaDTO ToOpremaDTO(this Oprema oprema)
        {
            return new OpremaDTO
            {
                IdOpreme = oprema.Idopreme,
                NazivOpreme = oprema.Nazivopreme,
                CijenaNajma = oprema.Cijenanajma
            };
        }
    }
}
