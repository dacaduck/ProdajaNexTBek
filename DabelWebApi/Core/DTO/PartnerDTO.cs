namespace DabelWebApi.Core.DTO
{
    public class PartnerDTO
    {
        public string IdPartnera { get; set; } = string.Empty;
        public string Ime { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Adresa { get; set; } = string.Empty;
        public string Grad { get; set; } = string.Empty; // U Dabel bazi je to sediste
        public string Delatnost { get; set; } = string.Empty;
        public string ZIP { get; set; } = string.Empty;
        public string PIB { get; set; } = string.Empty;
        public string MaticniBroj { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;
        public double Valuta { get; set; }  
        public double stopaPoreza { get; set; }
        public string Drzava { get; set; } = string.Empty;
        public string Lokacija { get; set; } = string.Empty;

        public FinKartaDTO FinKarta { get; set; } = new FinKartaDTO();
        public List<PartnerDostaveDTO> PartnerDostava { get; set; } = new List<PartnerDostaveDTO>();
        public PartnerRabatDTO PartnerRabat { get; set; } = new PartnerRabatDTO();
        public KomercijalistaDTO Komercijalisti { get; set; } = new KomercijalistaDTO();
        public string ValutaNovca { get; set; } = string.Empty;
    }
}
