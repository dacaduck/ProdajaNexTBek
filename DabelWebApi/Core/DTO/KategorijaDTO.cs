namespace DabelWebApi.Core.DTO
{
    public class KategorijaDTO
    {
        public int IdKategorije { get; set; }
        public string Naziv { get; set; }
        public string Deskripcija { get; set; }
        public int? RoditeljKategorija { get; set; }
        public List<KategorijaDTO> Deca { get; set; } = new List<KategorijaDTO>();
    }

}
