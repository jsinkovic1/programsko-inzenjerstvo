using CharterBackend.Dtos;
using CharterBackend.Models;

namespace CharterBackend.Mappers
{
    public static class UserMapper
    {
        public static UserDTO ToUserDTO(this Korisnik korisnikModel)
        {
            return new UserDTO
            {
                Idkorisnika = korisnikModel.Idkorisnika,
                Ime = korisnikModel.Ime,
                Prezime = korisnikModel.Prezime,
                Mail = korisnikModel.Mail,
                Uloga = korisnikModel.Uloga,
                Aktivan = korisnikModel.Aktivan
            };
        }
    }
}
