namespace DabelWebApi.Core.DTO
{
    using System.ComponentModel.DataAnnotations;

    public class KreirajKorisnikaDTO
    {
        public string IdKorisnika { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email je obavezan.")]
        [EmailAddress(ErrorMessage = "Email nije validan.")]
        public string Email { get; set; } = string.Empty;

        //[Required(ErrorMessage = "Lozinka je obavezna.")]
        //[MinLength(6, ErrorMessage = "Lozinka mora imati najmanje 4 karaktera.")]
        //public string Lozinka { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon je obavezan.")]
        [Phone(ErrorMessage = "Telefon nije validan.")]
        public string Telefon { get; set; } = string.Empty;

        [Required(ErrorMessage = "Partner je obavezan.")]
        public string Partner { get; set; } = string.Empty;

        [Required(ErrorMessage = "Korisničko ime je obavezno.")]
        public string KorisnickoIme { get; set; } = string.Empty;
        public string Lokacija { get; set; } = string.Empty;

    }

}
