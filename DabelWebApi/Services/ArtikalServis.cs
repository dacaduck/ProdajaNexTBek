using DabelWebApi.Core.DTO.NoviModeli;
using Microsoft.Data.SqlClient;

namespace DabelWebApi.Services
{
    public interface IArtikalServis
    {
        public Task<List<Artikal>> DajArtikalAsync(List<string> lista);
    }
    public class ArtikalServis : IArtikalServis
    {
        private readonly IConfiguration _configuration;
        public ArtikalServis(IConfiguration configuration) {
            _configuration = configuration;
        }

        public async Task<List<Artikal>> DajArtikalAsync(List<string> lista ) {
            List<Artikal> artikalLista = new List<Artikal>();
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            //dohvatam atribute artikala iz baze
            return artikalLista;
            foreach (var item in lista)
            {
                HashSet<string> atribut = new HashSet<string>();
                //using (SqlConnection conn = new SqlConnection(konekcija))
                //{
                //    await conn.OpenAsync();
                //    string query = "select * from ArtikalAtribut where IdArtikla = @Artikal";
                //    using var cmd = new SqlCommand(query, conn);
                //    cmd.Parameters.AddWithValue("@Artikal", item);
                //    using var reader = await cmd.ExecuteReaderAsync();
                //    while (await reader.ReadAsync())
                //    {
                //        string artikal = reader.GetString(0);
                //        rezultat.Add(artikal);
                //    }
                //    reader.Close();
                //}

                //using (SqlConnection conn = new SqlConnection(konekcija))
                //{
                //    await conn.OpenAsync();
                //    string query = "select Artikal as from PartnerAsortiman where Partner = @Partner and Lokacija = @Lokacija";
                //    using var cmd = new SqlCommand(query, conn);
                //    cmd.Parameters.AddWithValue("@Lokacija", lokacija);
                //    cmd.Parameters.AddWithValue("@Partner", partnerId);
                //    using var reader = await cmd.ExecuteReaderAsync();
                //    while (await reader.ReadAsync())
                //    {
                //        string artikal = reader.GetString(0);
                //        rezultat.Add(artikal);
                //    }
                //    reader.Close();
                //}
                Artikal artikal = new Artikal
                {
                    Id = item,
                    Naziv = "Naziv za " + item,
                    Barkod = "Barkod za " + item,
                    RobnaMarka = "Robna marka za " + item,
                    Model = "Model za " + item,
                    DrzavaPorekla = "Drzava porekla za " + item,
                    Deklaracija = "Deklaracija za " + item,
                    Materijal = "Materijal za " + item,
                    ZavrsnaObrada = "Zavrsna obrada za " + item,
                    JM = "JM za " + item,
                    Kategorija = "Kategorija za " + item,
                    Podkategorija = "Podkategorija za " + item,
                    KolicinaZaIzdavanje = 10.0,
                    KolicinaNaStanju = 100.0,
                    Pakovanje = 1.0,
                    NetoTezina = 2.0,
                    BrutoTezinaProcenat = 5.0,
                    Namena = "Namena za " + item,
                    URLSlikeS = "URLSlikeS za " + item,
                    URLSlikeT = "URLSlikeT za " + item,
                    URLSlikeK = "URLSlikeK za " + item,
                    Marketing = "Marketing za " + item,
                    Cena = 99.99,
                    AkcijskaCena = 79.99,
                    AkcijskaKolicina = 5.0,
                    DatumPristizanja = DateTime.Now
                };
                artikalLista.Add(artikal);
            }
        }
        //public List<string> DajAsortiman()
    }
}
