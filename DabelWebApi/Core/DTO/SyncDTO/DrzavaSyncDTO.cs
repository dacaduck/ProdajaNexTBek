namespace DabelWebApi.Core.DTO.SyncDTO
{
    public class DrzavaSyncDTO
    {
        public string Id { get; set; } = string.Empty;
        public string Naziv { get; set; } = string.Empty;
        public double stopaPoreza { get; set; }
    }
}
