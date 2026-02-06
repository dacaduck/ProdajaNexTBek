namespace DabelWebApi.Core.DTO
{
    public class DokumentZaSlanjeDTO
    {
        public int Id { get; set; }                          // Uvek 0 pri slanju
        public string Partner { get; set; }                  // IdPartnera
        public string MestoIsporuke { get; set; }            // Lokacija
        public string KomercijalistaId { get; set; }         // IdKomercijaliste
        public string Napomena { get; set; }                 // Napomena
        public List<StavkaZaSlanjeDTO> Stavke { get; set; }  // Lista stavki
    }
}
