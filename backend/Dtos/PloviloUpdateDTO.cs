using CharterBackend.Models;

namespace CharterBackend.Dtos
{
    public class PloviloUpdateDTO
    {
        public string Nazivplovila { get; set; } = null!;

        public int Godinaproizvodnje { get; set; }

        public int Kapacitet { get; set; }

        public int Brojkabina { get; set; }

        public int Brojlezajeva { get; set; }

        public string Model { get; set; } = null!;

        public decimal Dnevnacijenanajma { get; set; }

        public int Idluke { get; set; }

        public int Idtipaplovila { get; set; }

        public int Idproizvodaca { get; set; }

        public List<int> Idopreme { get; set; } = new List<int>();

        //public List<IFormFile> NoveSlike { get; set; } = new();

        //public List<int> ObrisiSlike { get; set; } = new();

        //public int? GlavnaSlikaId { get; set; }

        //public int? GlavnaNovaIndex { get; set; }
    }
}
