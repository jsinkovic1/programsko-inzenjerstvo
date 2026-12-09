namespace CharterBackend.Dtos
{
    public class ReservationDTO
    {
        public int Idtermina { get; set; }

        public DateTime Vrijemeod { get; set; }

        public DateTime Vrijemedo { get; set; }

        public string Status { get; set; } = null!;

        public int Idplovila { get; set; }

        public string Nazivplovila { get; set; } = null!;

        public int Idluke { get; set; }

        public string Nazivluke { get; set; } = null!;

        public decimal Iznos { get; set; }

        public int Brojosoba { get; set; }

        public List<DodatnaOpremaDTO>? DodatnaOprema { get; set; } = null;

        public List<UslugaDTO>? DodatneUsluge { get; set; } = null;
    }
}
