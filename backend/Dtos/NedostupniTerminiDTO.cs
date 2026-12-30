namespace CharterBackend.Dtos
{
    public class NedostupniTerminiDTO
    {
        public int Idtermina { get; set; }

        public DateTime VrijemeOd { get; set; }

        public DateTime VrijemeDo { get; set; }

        public string Status { get; set; } = null!;

        public int Idplovila { get; set; }

        public string Opis { get; set; } = null!;
    }
}
