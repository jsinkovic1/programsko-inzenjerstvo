namespace CharterBackend.Dtos
{
    public class ReservationRequestDTO
    {
        public int idKorisnika { get; set; }
        public int Idplovila { get; set; }
        public int Brojosoba { get; set; }
        public DateTime Vrijemeod { get; set; }
        public DateTime Vrijemedo { get; set; }
        public List<(int idopreme, int kolicinaopreme)>? Dodatnaoprema { get; set; } = null;
        public List<int>? DodatneUsluge { get; set; } = null;

    }
}
