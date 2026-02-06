namespace DabelWebApi.Core.DTO
{
    public class POA
    {
        public string IdArtikla { get; set; } = string.Empty;
        public string IdKorisnika { get; set; } = string.Empty;
        public int Status { get; set; } // Ukoliko je artikala omiljeno, 0 - nije omiljeno, 1 - omiljeno
    }
}
