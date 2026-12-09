namespace CharterBackend.Dtos
{
    public class EditReservationDTO
    {
        public int idKorisnika { get; set; }
        public int? Brojosoba { get; set; } = null;
        public DateTime? Vrijemeod { get; set; } = null;
        public DateTime? Vrijemedo { get; set; } = null;
        public List<DodatnaOpremaDTO>? Dodatnaoprema { get; set; } = null;
        public List<int>? DodatneUsluge { get; set; } = null;
    }
}
