namespace DabelWebApi.Core.DTO
{
    public class ArtikalStanjeDTO
    {
        public string IdSkladista { get; set; } = string.Empty;
        public string IdArtikla { get; set; } = string.Empty;
        public double Kolicina { get; set; }
    }
}
