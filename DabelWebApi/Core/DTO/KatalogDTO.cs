namespace DabelWebApi.Core.DTO
{
    public class KatalogDTO
    {
        public string Naziv { get; set; } = string.Empty;
        public string Putanja { get; set; } = string.Empty;
        public string ThumbnailPutanja { get; set; } = string.Empty;
        public DateTime DatumDodavanja { get; set; }
    }

}
