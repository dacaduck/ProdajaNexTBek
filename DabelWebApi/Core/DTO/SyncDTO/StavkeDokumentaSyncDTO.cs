using Microsoft.Identity.Client;

namespace DabelWebApi.Core.DTO.SyncDTO
{
    public class StavkeDokumentaSyncDTO
    {
        public string artikal { get; set; } = string.Empty;
        public double cena { get; set; }
        public double kolicina { get; set; }
    }
}
