namespace DabelWebApi.Core.DTO.SyncDTO
{
    public class PartnerAkcijeSyncDTO
    {
        public string artikal { get; set; } = string.Empty;
        public string partner { get; set; } = string.Empty;
        public double cena { get; set; }
        public DateTime datumOd { get; set; }
        public DateTime datumDo { get; set; }
        public double minimalnakolicina { get; set; }
    }
}
