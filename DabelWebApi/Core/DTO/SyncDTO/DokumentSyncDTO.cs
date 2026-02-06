namespace DabelWebApi.Core.DTO.SyncDTO
{
    public class DokumentSyncDTO
    {
        public int id { get; set; }
        public string partner { get; set; } = string.Empty;
        public string mestoIsporuke { get; set; } = string.Empty;
        public string komercijalistaId { get; set; } = string.Empty;
        public string napomena { get; set; } = string.Empty;
        public DateTime datum { get; set; }

        public List<StavkeDokumentaSyncDTO> stavke { get; set; } = new List<StavkeDokumentaSyncDTO>();
    }
}
