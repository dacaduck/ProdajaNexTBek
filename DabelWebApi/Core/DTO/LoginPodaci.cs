namespace DabelWebApi.Core.DTO
{
    public class LoginPodaci
    {
        public string idKorisnika { get; set; } = string.Empty;
        public string KorisnickoIme { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Lozinka { get; set; } = string.Empty;
        public string WEBUloga { get; set; } = string.Empty;
        public string Drzava { get; set; } = string.Empty;
        public bool isVerifikovan { get; set; }
        public string Partner { get; set; } = string.Empty;

        public FinKartaDTO FinKarta { get; set; } = new FinKartaDTO();
    }
}
