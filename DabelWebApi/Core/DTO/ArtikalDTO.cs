namespace DabelWebApi.Core.DTO
{
    public class ArtikalDTO
    {
        public string IdArtikla { get; set; } = string.Empty;
        public string Naziv { get; set; } = string.Empty;
        public string Barkod { get; set; } = string.Empty;
        public string JM { get; set; } = string.Empty;
        public string KategorijaId { get; set; } = string.Empty;
        public string Kolicina { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int KolZaIzdavanje { get; set; }
        

        public List<CeneDTO> ArtikalCene { get; set; } = new List<CeneDTO>();
        public List<ArtikalAtributDTO> ArtikalAtributi { get; set; } = new List<ArtikalAtributDTO>();
        public List<DatumPristizanjaArtiklaDTO> DatumPristizanja { get; set; } = new List<DatumPristizanjaArtiklaDTO>();
        public List<PartnerAsortimanDTO> PartnerAsortiman { get; set; } = new List<PartnerAsortimanDTO>();
        public List<ArtikalIstorijaDTO> ArtikalIstorija { get; set; } = new List<ArtikalIstorijaDTO>();
    }
}
