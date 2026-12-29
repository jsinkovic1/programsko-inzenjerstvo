using System.ComponentModel.DataAnnotations;

namespace CharterBackend.Dtos
{
    public class MeUpdateDTO
    {
        [Required, StringLength(50)]
        public string Ime { get; set; } = null!;

        [Required, StringLength(50)]
        public string Prezime { get; set; } = null!;

        [Required, EmailAddress, StringLength(100)]
        public string Mail { get; set; } = null!;
    }

    public class UserUpsertDTO : MeUpdateDTO
    {
        [Required, AllowedValues("KORISNIK", "SKIPER", "MEHANIČAR", "KUHAR", "ČISTAČ", "VODITELJ", "ADMINISTRATOR")]
        public string Uloga { get; set; } = null!;

        public bool? Aktivan { get; set; }
    }
}
