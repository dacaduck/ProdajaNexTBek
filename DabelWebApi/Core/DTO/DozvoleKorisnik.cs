namespace DabelWebApi.Core.DTO
{
    public class DozvoleKorisnik
    {
        public int Id { get; set; }
        public int IdDozvole { get; set; }
        public string imeDozvole { get; set; } = string.Empty;
        public string IdKorisnika { get; set; }
        public int Status { get; set; }
    }

}
