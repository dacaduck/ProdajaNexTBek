namespace DabelWebApi.Core.DTO
{
    public class ValutaCene
    {
        public string Valuta { get; set; } = string.Empty;

        public List<Cena> ListaCena { get; set; } = new List<Cena>();
    }

}
