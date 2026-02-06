namespace DabelWebApi.Core.DTO
{
    public class CeneDTO
    {
        public string Id { get; set; } = string.Empty;
        public string IdCenovnika { get; set; } = string.Empty;
        public string ValutaISO { get; set; } = string.Empty;
        public string IdArtikla { get; set; } = string.Empty;
        public double Cena { get; set; }
        public AkcijeDTO Akcija { get; set; }
    }
}
