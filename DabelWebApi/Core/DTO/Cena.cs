namespace DabelWebApi.Core.DTO
{
    public class Cena
    {
        public string idArtikla { get; set; } = string.Empty;
        public double OsnovnaCena { get; set; }
        public double AkcijskaCena { get; set; }
        public double Kolicina { get; set; }
    }
}
