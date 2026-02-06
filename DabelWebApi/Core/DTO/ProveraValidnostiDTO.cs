namespace DabelWebApi.Core.DTO
{
    public class ProveraValidnostiDTO
    {
        public List<string> Ids { get; set; } = new List<string>();
        public List<string> BarKod { get; set; } = new List<string>();
        public List<string> Kolicina { get; set; } = new List<string>();
        public string partner { get; set; } = string.Empty;

    }
}
