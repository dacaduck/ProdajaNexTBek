namespace DabelWebApi.Core.DTO
{
    public class StavkeDokumentaDTO
    {
        public int Id { get; set; }
        public int BrojDokumenta { get; set; }
        public string IdArtikla { get; set; } = string.Empty;
        public string NazivArtikla { get; set; } = string.Empty;
        public double Cena { get; set; }
        public string? JM { get; set; } = string.Empty;
        public double OriginalnaCena { get; set; }
        public double Kolicina { get; set; }
        public string PDV { get; set; } = string.Empty;
        public double UkupnaCena { get; set; }
    }
}
