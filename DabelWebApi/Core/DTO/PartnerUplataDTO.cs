namespace DabelWebApi.Core.DTO
{
    public class PartnerUplataDTO
    {
        public int id { get; set; }
        public string partner { get; set; } = string.Empty;
        public decimal potrazuje { get; set; }
        public DateTime datumPristizanja { get; set; }
    }
}
