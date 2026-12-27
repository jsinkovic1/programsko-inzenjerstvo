using System.ComponentModel.DataAnnotations;

namespace CharterBackend.Dtos
{
    public class OpremaUpsertDTO
    {
        public string NazivOpreme { get; set; } = null!;

        [Range(0, 99999999.99)]
        public decimal CijenaNajma { get; set; }
    }
}
