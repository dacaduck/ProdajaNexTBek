namespace DabelWebApi.Core.DTO
{
    public class DokumentZaDabelDTO
    {
        public string partner { get; set; } = string.Empty;
        public string mestoIsporuke { get; set; } = string.Empty;
        public string komercijalistaId { get; set; } = string.Empty;
        public string valuta { get; set; } = string.Empty;

        public string napomena { get; set; } = string.Empty;
        public List<DabelDokumentStavkeDTO> stavke { get; set; } = new List<DabelDokumentStavkeDTO>();
    }
}