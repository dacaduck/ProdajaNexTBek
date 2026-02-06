using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DabelWebApi.Core.DTO.SyncDTO
{
    public class PartnerSyncDTO
    {
        public string partner { get; set; } = string.Empty;
        public string naziv { get; set; } = string.Empty;
        public string email { get; set; } = string.Empty;
        public string adresa { get; set; } = string.Empty;
        public string sediste { get; set; } = string.Empty;
        public string drzava { get; set; } = string.Empty;
        public double stopaPoreza { get; set; }
        public string postBroj { get; set; } = string.Empty;
        public string idKomercijaliste { get; set; } = string.Empty;
        public double valuta { get; set; }
        public string pib { get; set; } = string.Empty;
    }
}
