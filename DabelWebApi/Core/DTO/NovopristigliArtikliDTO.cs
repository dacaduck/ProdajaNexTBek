using DocumentFormat.OpenXml.Office.CoverPageProps;
using System.Text.Json.Serialization;

namespace DabelWebApi.Core.DTO
{
    public class NovopristigliArtikliDTO
    {
        [JsonPropertyName("idArtikla")]
        public string Artikal { get; set; } = string.Empty;

        public string Kolicina { get; set; } = string.Empty;

        public DateTime Datum { get; set; }

        public int KolZaIzdavanje { get; set; }
        public string? Naziv { get; set; } = string.Empty;
        public string JM { get; set; } = string.Empty;

        public List<CeneDTO> ArtikalCene { get; set; } = new List<CeneDTO>();
        public List<ArtikalAtributDTO> ArtikalAtributi { get; set; } = new List<ArtikalAtributDTO>();

    }
}
