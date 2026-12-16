namespace CharterBackend.Dtos
{
    public class DodatnaOpremaDTO
    {
        public int idopreme { get; set; }

        public int? idtermina { get; set; } = null;

        public int? kolicinaopreme { get; set; } = null;

        public decimal cijenadodatneopreme { get; set; }

        public string? Nazivopreme { get; set; } = null!;
    }
}
