using DabelWebApi.Core.DTO.SyncDTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace DabelWebApi.Controllers.Sinhronizacija
{
    public class DokumentSync : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public DokumentSync(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet("DajDokumentaAsync")]
        public async Task<IActionResult> DajDokumentaAsync()
        {
            var dokumenta = new List<DokumentSyncDTO>();

            HttpClientHandler handler = new HttpClientHandler();
            handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;

            string token = string.Empty;

            using (HttpClient client = new HttpClient(handler))
            {

                var request = new HttpRequestMessage
                {
                    Method = HttpMethod.Post,
                    RequestUri = new Uri("http://94.230.179.194:2034/api/v2/Logovanje/DohvatiToken"),
                    Content = new StringContent("{\"KorisnickoIme\":\"danilo.d@dabel.rs\",\"lozinka\":\"DabelTest123!!!321323\"}", Encoding.UTF8, "application/json")
                };
                try
                {
                    HttpResponseMessage response = await client.SendAsync(request);
                    token = await response.Content.ReadAsStringAsync();
                    token = token.Split("{\"token\":\"")[1];
                    token = token.Split("\"}")[0];


                    Console.WriteLine($"Status Code: {response.StatusCode}");
                    Console.WriteLine("Response Data:");
                    Console.WriteLine(token);

                    client.DefaultRequestHeaders.Authorization =
                     new AuthenticationHeaderValue("Bearer", token);

                    var request2 = new HttpRequestMessage
                    {
                        Method = HttpMethod.Get,
                        RequestUri = new Uri("http://10.0.0.63:2034/api/v2/Dokument/Narudzbenica")
                    };
                    try
                    {
                        HttpResponseMessage response2 = await client.SendAsync(request2);
                        string responseData = await response2.Content.ReadAsStringAsync();

                        dokumenta = JsonSerializer.Deserialize<List<DokumentSyncDTO>>(responseData);

                        Console.WriteLine($"Status Code: {response.StatusCode}");
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine("Exception occurred: " + ex.Message);
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Exception occurred: " + ex.Message);
                }
            }

            string webConn = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(webConn))
            {
                conn.Open();
                foreach (var dokument in dokumenta)
                {
                    var proveraCMD = new SqlCommand("SELECT COUNT(1) FROM Dokument WHERE BrojDokumenta = @BrojDokumenta", conn);
                    proveraCMD.Parameters.AddWithValue("@BrojDokumenta", dokument.id.ToString());
                    int postoji = (int)proveraCMD.ExecuteScalar();

                    if (postoji == 0)
                    {
                        var cmd = new SqlCommand("INSERT INTO Dokument (IdPartnera, Lokacija, BrojDokumenta, IdKomercijaliste, napomena, DatumDokumenta, Tip) VALUES " +
                                                "(@IdPartnera, @Lokacija, @BrojDokumenta,@IdKomercijaliste, @napomena, @DatumDokumenta, 'Narudžbenica')", conn);
                        cmd.Parameters.AddWithValue("@IdPartnera", dokument.partner);
                        cmd.Parameters.AddWithValue("@Lokacija", dokument.mestoIsporuke);
                        cmd.Parameters.AddWithValue("@BrojDokumenta", dokument.id);
                        cmd.Parameters.AddWithValue("@IdKomercijaliste", dokument.komercijalistaId);
                        cmd.Parameters.AddWithValue("@napomena", dokument.napomena);
                        cmd.Parameters.AddWithValue("@DatumDokumenta", dokument.datum);
                        cmd.ExecuteNonQuery();

                        foreach (var stavka in dokument.stavke)
                        {
                            try
                            {
                                using var cmdStavka = new SqlCommand(@"INSERT INTO StavkeDokumenta (IdDokumenta, IdArtikla, Cena, Kolicina) 
                                               VALUES (@IdDokumenta, @IdArtikla, @Cena, @Kolicina)", conn);
                                cmdStavka.Parameters.AddWithValue("@IdDokumenta", dokument.id);
                                cmdStavka.Parameters.AddWithValue("@IdArtikla", stavka.artikal);
                                cmdStavka.Parameters.AddWithValue("@Cena", stavka.cena);
                                cmdStavka.Parameters.AddWithValue("@Kolicina", stavka.kolicina);
                                cmdStavka.ExecuteNonQuery();
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"❌ Greska pri upisu stavke artikla {stavka.artikal}: {ex.Message}");
                            }
                        }
                    }
                    else
                    {
                        var updateCMD = new SqlCommand(@"UPDATE Dokument SET IdPartnera = @IdPartnera, Lokacija = @Lokacija, IdKomercijaliste = @IdKomercijaliste,
                                                        napomena = @napomena, DatumDokumenta = @DatumDokumenta, Tip = 'Narudžbenica' WHERE BrojDokumenta = @BrojDokumenta", conn);
                        updateCMD.Parameters.AddWithValue("@IdPartnera", dokument.partner);
                        updateCMD.Parameters.AddWithValue("@Lokacija", dokument.mestoIsporuke);
                        updateCMD.Parameters.AddWithValue("@BrojDokumenta", dokument.id);
                        updateCMD.Parameters.AddWithValue("@IdKomercijaliste", dokument.komercijalistaId);
                        updateCMD.Parameters.AddWithValue("@napomena", dokument.napomena);
                        updateCMD.Parameters.AddWithValue("@DatumDokumenta", dokument.datum);
                        updateCMD.ExecuteNonQuery();

                        var deleteStavkeCMD = new SqlCommand("DELETE FROM StavkeDokumenta WHERE IdDokumenta = @IdDokumenta", conn);
                        deleteStavkeCMD.Parameters.AddWithValue("@IdDokumenta", dokument.id);
                        deleteStavkeCMD.ExecuteNonQuery();

                        foreach (var stavka in dokument.stavke)
                        {
                            try
                            {
                                using var cmdStavka = new SqlCommand(@"INSERT INTO StavkeDokumenta (IdDokumenta, IdArtikla, Cena, Kolicina) 
                                                   VALUES (@IdDokumenta, @IdArtikla, @Cena, @Kolicina)", conn);
                                cmdStavka.Parameters.AddWithValue("@IdDokumenta", dokument.id);
                                cmdStavka.Parameters.AddWithValue("@IdArtikla", stavka.artikal);
                                cmdStavka.Parameters.AddWithValue("@Cena", stavka.cena);
                                cmdStavka.Parameters.AddWithValue("@Kolicina", stavka.kolicina);
                                cmdStavka.ExecuteNonQuery();
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"❌ Greska pri upisu stavke artikla {stavka.artikal}: {ex.Message}");
                            }
                        }
                    }
                }
                conn.Close();
            }
            return Ok(dokumenta);
        }
    }
}
