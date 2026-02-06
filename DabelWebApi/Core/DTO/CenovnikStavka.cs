namespace DabelWebApi.Core.DTO
{
    public class CenovnikStavka
    {
        public string idArtikla { get; set; } = string.Empty;
        public string NazivArtikla { get; set; } = string.Empty;
        public string KategorijaId { get; set; } = string.Empty;
        public string NazivKategorije { get; set; } = string.Empty;
        public int KolZaIzdavanje { get; set; }
        public decimal Cena { get; set; }
        public decimal CenaSaRabatom { get; set; }
    }
}
