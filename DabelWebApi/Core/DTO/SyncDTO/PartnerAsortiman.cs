namespace DabelWebApi.Core.DTO.SyncDTO
{
    public class  PartnerAsortiman
    {
        public string partner { get; set; } = string.Empty;
        public string artikal { get; set; } = string.Empty; 
    }

    public class PartnerAsortimanBulk
    {
        public string Partner { get; set; } = string.Empty;
        public string Artikal { get; set; } = string.Empty;
    }
}
