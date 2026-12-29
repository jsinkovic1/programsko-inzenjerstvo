namespace CharterBackend.Dtos
{
    public class UserDTO
    {
        public int Idkorisnika { get; set; }

        public string Ime { get; set; } = null!;

        public string Prezime { get; set; } = null!;

        public string Mail { get; set; } = null!;

        public string Uloga { get; set; } = null!;

        public bool Aktivan { get; set; }
    }
}
