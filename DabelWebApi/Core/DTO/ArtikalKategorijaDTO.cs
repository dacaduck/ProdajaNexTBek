namespace DabelWebApi.Core.DTO
{
    public class ArtikalKategorijaDTO
    {
        public string IdKategorije { get; set; } = string.Empty;
        public string Naziv { get; set; } = string.Empty;
        public string RoditeljKategorija { get; set; } = string.Empty;
        public string Deskripcija { get; set; } = string.Empty;
    }
}
