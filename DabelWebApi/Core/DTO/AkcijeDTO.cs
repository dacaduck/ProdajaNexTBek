namespace DabelWebApi.Core.DTO
{
    public class AkcijeDTO
    {
        public string IdArtikla { get; set; } = string.Empty;
        public string? Naziv { get; set; } = string.Empty;
        public double Cena { get; set; }
        public DateTime DatumOd { get; set; }
        public DateTime DatumDo { get; set; }
        public int Kolicina { get; set; }
        public double RegularnaCena { get; set; }
        public string MagacinskaKolicina { get; set; } = string.Empty;
    }
}
