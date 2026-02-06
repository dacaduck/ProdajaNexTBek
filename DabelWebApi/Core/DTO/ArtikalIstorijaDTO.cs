namespace DabelWebApi.Core.DTO
{
    public class ArtikalIstorijaDTO
    {
        public string idArtikla { get; set; } = string.Empty;
        public string idPartnera { get; set; } = string.Empty;
        public DateTime DatumPoslednjeKupovine { get; set; }
        public float Kolicina { get; set; }
        public string Naziv { get; set; } = string.Empty;
        public string PreostalaKolicina { get; set; } = string.Empty;
    }
}
