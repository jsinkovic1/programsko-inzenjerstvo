namespace CharterBackend.Dtos
{
    public class UslugaDTO
    {
        public int Idusluge { get; set; }

        public string Nazivusluge { get; set; } = null!;

        public decimal Cijenausluge { get; set; }

        public string? PotrebnaSpecijalnost { get; set; }
    }
}
