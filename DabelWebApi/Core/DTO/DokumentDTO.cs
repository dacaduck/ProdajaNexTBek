using System.Text.Json.Serialization;

namespace DabelWebApi.Core.DTO
{
    public class DokumentDTO
    {
        public string Tip { get; set; } = string.Empty;
        public string IdPartnera { get; set; } = string.Empty;
        public string IdKorisnika { get; set; } = string.Empty;
        public double BrojDokumenta { get; set; }
        public string IdKomercijaliste { get; set; } = string.Empty;
        public DateTime? DatumDokumenta { get; set; }
        public DateTime? DatumVazenja { get; set; }
        public string Lokacija { get; set; } = string.Empty;
        public string napomena { get; set; } = string.Empty;
        public int? Status { get; set; }
        public int? Dostava { get; set; }
        public string Valuta { get; set; } = string.Empty;

        public List<StavkeDokumentaDTO> StavkeDokumenata { get; set; } = new List<StavkeDokumentaDTO>();
    }
}
