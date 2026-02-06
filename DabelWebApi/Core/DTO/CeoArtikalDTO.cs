namespace DabelWebApi.Core.DTO
{
    public class CeoArtikalDTO
    {
        public string Id { get; set; } = string.Empty;
        public string Naziv { get; set; } = string.Empty;
        public string Barkod { get; set; } = string.Empty;
        public string JM { get; set; } = string.Empty;
        public string Cena { get; set; } = string.Empty;
        public List<ArtikalAtributDTO> Atributi { get; set; } = new List<ArtikalAtributDTO>();
        public List<AkcijeDTO> Akcije { get; set; } = new List<AkcijeDTO>();
    }
}
