namespace DabelWebApi.Core.DTO
{
    public class UsloviProdajeDTO
    {
        public string Artikal { get; set; } = string.Empty;
        public string IdPartnera { get; set; } = string.Empty;
        public double Rabat { get; set; }
        public double Granica { get; set; }
        public double Cena { get; set; }
        public double VlasnikTC { get; set; }
        public DateTime DatumOd { get; set; }
        public DateTime DatumDo { get; set; }

    }
}
