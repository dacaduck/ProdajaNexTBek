using System.ComponentModel.DataAnnotations;

namespace DabelWebApi.DTO
{
    public class PromenaPodatakaKorisnikaDTO
    {
        public string Email { get; set; } = string.Empty;

        public string Lozinka { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon je obavezan.")]
        [Phone(ErrorMessage = "Telefon nije validan.")]
        public string Telefon { get; set; } = string.Empty;

        [Required(ErrorMessage = "Korisničko ime je obavezno.")]
        public string KorisnickoIme { get; set; } = string.Empty;
    }
}
