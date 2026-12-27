using System.ComponentModel.DataAnnotations;

namespace CharterBackend.Dtos
{
    public class UslugaUpsertDTO
    {
        public string Nazivusluge { get; set; } = null!;

        [Range(0, 99999999.99)]
        public decimal Cijenausluge { get; set; }

        [AllowedValues(null, "SKIPER", "MEHANIČAR", "KUHAR", "ČISTAČ")]
        public string? PotrebnaSpecijalnost { get; set; }
    }
}
