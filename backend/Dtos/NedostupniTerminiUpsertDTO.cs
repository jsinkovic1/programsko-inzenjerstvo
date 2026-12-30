using System.ComponentModel.DataAnnotations;

namespace CharterBackend.Dtos
{
    public class NedostupniTerminiUpsertDTO
    {
        public DateTime VrijemeOd { get; set; }

        public DateTime VrijemeDo { get; set; }

        public int Idplovila { get; set; }

        [Required, MaxLength(255)]
        public string Opis { get; set; } = null!;
    }
}
