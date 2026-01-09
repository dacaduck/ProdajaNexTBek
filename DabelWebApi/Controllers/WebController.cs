using ClosedXML.Excel;
using DabelWebApi.DTO;
using DabelWebApi.Services;
using DocumentFormat.OpenXml.Drawing.Charts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using PdfSharpCore.Drawing;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Net.Http;
using System.Security.Claims;
using System.Text;


namespace DabelWebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WebController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<WebController> _logger;
        private readonly IEmailSender _emailSender;
        private readonly HttpClient _httpClient;
        //private readonly IKatalogService _katalogService;

        public WebController(IConfiguration configuration, ILogger<WebController> logger, IEmailSender emailSender, HttpClient httpClient)
        {
            _configuration = configuration;
            _logger = logger;
            _emailSender = emailSender ?? throw new ArgumentNullException(nameof(emailSender));
            _httpClient = httpClient;
        }

        //[HttpPost("UploadKatalog")]
        //public async Task<IActionResult> UploadKatalog([FromForm] IFormFile katalog)
        //{
        //    if (katalog == null)
        //        return BadRequest("Fajl nije prosleđen.");

        //    try
        //    {
        //        var (pdfPath, thumbnailPath) = await _katalogService.SaveKatalogAsync(katalog);

        //        using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
        //        await conn.OpenAsync();

        //        var query = @"INSERT INTO Katalozi (Naziv, Putanja, ThumbnailPutanja, DatumDodavanja) VALUES (@Naziv, @Putanja, @ThumbnailPutanja, @DatumDodavanja)";

        //        using var cmd = new SqlCommand(query, conn);
        //        cmd.Parameters.AddWithValue("@Naziv", katalog.FileName);
        //        cmd.Parameters.AddWithValue("@Putanja", pdfPath);
        //        cmd.Parameters.AddWithValue("@ThumbnailPutanja", thumbnailPath);
        //        cmd.Parameters.AddWithValue("@DatumDodavanja", DateTime.UtcNow);

        //        await cmd.ExecuteNonQueryAsync();

        //        return Ok(new
        //        {
        //            Message = "Katalog uspešno sačuvan.",
        //            PdfPath = pdfPath,
        //            ThumbnailPath = thumbnailPath
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, "Greška pri uploadu: " + ex.Message);
        //    }
        //}

        [HttpGet("KategorijeNavigacija")]
        public IActionResult GetKategorijeNavigacija()
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            List<KategorijaDTO> sveKategorije = new List<KategorijaDTO>();

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string query = @"SELECT IdKategorije, Naziv, RoditeljKategorija, Deskripcija FROM ArtikalKategorija";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            sveKategorije.Add(new KategorijaDTO
                            {
                                IdKategorije = Convert.ToInt32(reader["IdKategorije"]),
                                Naziv = reader["Naziv"].ToString(),
                                RoditeljKategorija = reader["RoditeljKategorija"] == DBNull.Value || string.IsNullOrWhiteSpace(reader["RoditeljKategorija"].ToString()) ? null : (int?)Convert.ToInt32(reader["RoditeljKategorija"]),
                                Deskripcija = reader["Deskripcija"].ToString()
                            });
                        }
                    }
                }
                conn.Close();
            }

            // Povezivanje hijerarhije
            var kategorijeLookup = sveKategorije.ToDictionary(k => k.IdKategorije);
            List<KategorijaDTO> rootKategorije = new List<KategorijaDTO>();

            foreach (var kat in sveKategorije)
            {
                if (kat.RoditeljKategorija.HasValue && kategorijeLookup.ContainsKey(kat.RoditeljKategorija.Value))
                {
                    kategorijeLookup[kat.RoditeljKategorija.Value].Deca.Add(kat);
                }
                else
                {
                    rootKategorije.Add(kat); // U master kategoriju dodajemo sve elemente kategorije niže vrednosti
                }
            }
            return Ok(rootKategorije);
        }

        [HttpGet("DajSveKataloge")]
        public IActionResult DajSveKataloge()
        {
            var connectionString = _configuration.GetConnectionString("DefaultConnection");
            var katalozi = new List<KatalogDTO>();

            try
            {
                using (var conn = new SqlConnection(connectionString))
                {
                    conn.Open();

                    string query = @"SELECT Naziv, Putanja, ThumbnailPutanja, DatumDodavanja FROM Katalozi ORDER BY DatumDodavanja DESC";

                    using (var cmd = new SqlCommand(query, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var putanja = reader["Putanja"]?.ToString();
                            var thumbnailPutanja = reader["ThumbnailPutanja"]?.ToString();

                            var katalog = new KatalogDTO
                            {
                                Naziv = reader["Naziv"]?.ToString(),
                                Putanja = string.IsNullOrEmpty(putanja) ? null : $"{Request.Scheme}://{Request.Host}{putanja}",
                                ThumbnailPutanja = string.IsNullOrEmpty(thumbnailPutanja) ? null : $"{Request.Scheme}://{Request.Host}{thumbnailPutanja}",
                                DatumDodavanja = reader.GetDateTime(reader.GetOrdinal("DatumDodavanja"))
                            };
                            katalozi.Add(katalog);
                        }
                    }
                }
                return Ok(katalozi);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Greška prilikom čitanja kataloga: {ex.Message}");
            }
        }

        [HttpGet("DajDozvoleKorisnika")]
        public IActionResult DajDozvoleKorisnika([FromQuery] string? idKorisnika, string? idDozvole)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            List<DozvoleKorisnik> dozvole = new();

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();

                string query = @"SELECT DozvoleKorisnik.id, DozvoleKorisnik.idDozvole, DozvoleKorisnik.idKorisnika, DozvoleKorisnik.Status, WEBDozvole.Dozvola FROM DozvoleKorisnik 
                         LEFT JOIN WEBDozvole ON WEBDozvole.id = DozvoleKorisnik.idDozvole";

                List<string> uslovi = new();
                var cmd = new SqlCommand();
                cmd.Connection = conn;

                if (!string.IsNullOrEmpty(idKorisnika))
                {
                    uslovi.Add("DozvoleKorisnik.idKorisnika = @idKorisnika");
                    cmd.Parameters.AddWithValue("@idKorisnika", idKorisnika);
                }

                if (!string.IsNullOrEmpty(idDozvole))
                {
                    uslovi.Add("DozvoleKorisnik.idDozvole = @idDozvole");
                    cmd.Parameters.AddWithValue("@idDozvole", idDozvole);
                }

                if (uslovi.Count > 0)
                {
                    query += " WHERE " + string.Join(" AND ", uslovi);
                }

                cmd.CommandText = query;

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        dozvole.Add(new DozvoleKorisnik
                        {
                            Id = reader.GetInt32(0),
                            IdDozvole = reader.GetInt32(1),
                            IdKorisnika = reader.GetString(2),
                            Status = reader.GetInt32(3),
                            imeDozvole = reader.GetString(4)
                        });
                    }
                }
            }
            return Ok(dozvole);
        }

        [HttpPost("UpdateDozvole")]
        public IActionResult UpdateDozvole(string idKorisnika, [FromBody] List<int> dozvoleZaToggle)
        {
            if (string.IsNullOrEmpty(idKorisnika))
                return BadRequest("idKorisnika je obavezan.");

            if (dozvoleZaToggle == null || dozvoleZaToggle.Count == 0)
                return BadRequest("Lista dozvola za promenu statusa je obavezna.");

            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();

                using (SqlTransaction transaction = conn.BeginTransaction())
                {
                    try
                    {
                        string query = @"UPDATE DozvoleKorisnik SET Status = CASE WHEN Status = 1 THEN 0 ELSE 1 END WHERE idKorisnika = @idKorisnika AND idDozvole = @idDozvole";

                        using (SqlCommand cmd = new SqlCommand(query, conn, transaction))
                        {
                            cmd.Parameters.Add("@idKorisnika", SqlDbType.NVarChar);

                            var paramDozvole = cmd.Parameters.Add("@idDozvole", SqlDbType.Int);

                            cmd.Parameters["@idKorisnika"].Value = idKorisnika;

                            foreach (var dozvolaId in dozvoleZaToggle)
                            {
                                paramDozvole.Value = dozvolaId;
                                int affectedRows = cmd.ExecuteNonQuery();

                                // Ukoliko korisnik nema dozvolu za koju je pozvan, kreiraj mu tu dozvolu i stavi status 1
                                if (affectedRows == 0)
                                {
                                    using (SqlCommand insertCmd = new SqlCommand(
                                        "INSERT INTO DozvoleKorisnik (idKorisnika, idDozvole, Status) VALUES (@idKorisnika, @idDozvole, 1)",
                                        conn, transaction))
                                    {
                                        insertCmd.Parameters.AddWithValue("@idKorisnika", idKorisnika);
                                        insertCmd.Parameters.AddWithValue("@idDozvole", dozvolaId);
                                        insertCmd.ExecuteNonQuery();
                                    }
                                }
                            }
                        }
                        transaction.Commit();
                        return Ok("Statusi dozvola su uspešno promenjeni.");
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return StatusCode(500, $"Greška pri ažuriranju dozvola: {ex.Message}");
                    }
                }
            }
        }

        [HttpGet("DajDozvole")]
        public IActionResult DajDozvole()
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            List<Dozvole> dozvole = new();

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();

                string query = "SELECT * FROM WEBDozvole";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            dozvole.Add(new Dozvole()
                            {
                                id = reader.GetInt32(reader.GetOrdinal("id")),
                                Dozvola = reader.GetString(reader.GetOrdinal("Dozvola"))
                            });
                        }
                    }
                }
                return Ok(dozvole);
            }
        }

        [Authorize]
        [HttpGet("PreuzmiCenovnik")]
        public IActionResult PreuzmiCenovnik()
        {
            try
            {
                string korisnikId = User.FindFirst("partner")?.Value;

                if (string.IsNullOrEmpty(korisnikId))
                {
                    _logger.LogWarning("PreuzmiCenovnik: korisnikId je null ili prazan.");
                    return Unauthorized();
                }

                var cenovnikStavke = new List<CenovnikStavka>();
                string konekcija = _configuration.GetConnectionString("DefaultConnection");

                using (SqlConnection conn = new SqlConnection(konekcija))
                {
                    conn.Open();

                    var query = @"SELECT DISTINCT 
                                a.IdArtikla, 
                                a.Naziv AS NazivArtikla, 
                                a.KategorijaId, 
                                ak.Naziv AS NazivKategorije,
                                ISNULL(a.KolZaIzdavanje, 0) AS KolZaIzdavanje, 
                                CAST(ISNULL(ac.Cena, 0) AS decimal(18, 2)) AS Cena, 
                                ROUND(ISNULL(ac.Cena - (ac.Cena * ISNULL(r.Rabat, 0) / 100.0), 0), 0) AS CenaSaRabatom 
                                FROM Artikal a
                                LEFT JOIN PartnerAsortiman pa ON a.IdArtikla = pa.Artikal
                                LEFT JOIN ArtikalCena ac ON a.IdArtikla = ac.IdArtikla
                                LEFT JOIN Rabat r ON pa.Partner = r.IdPartnera
                                LEFT JOIN ArtikalKategorija ak ON a.KategorijaId = ak.IdKategorije
                                LEFT JOIN LoginPodaci on pa.partner = LoginPodaci.IdKorisnika
                                WHERE LoginPodaci.partner = @korisnikId";

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@korisnikId", korisnikId);
                        int brojprocitanih = 0;
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                brojprocitanih++;
                                cenovnikStavke.Add(new CenovnikStavka
                                {
                                    idArtikla = reader.IsDBNull(reader.GetOrdinal("IdArtikla")) ? "" : reader.GetString(reader.GetOrdinal("IdArtikla")),
                                    NazivArtikla = reader.IsDBNull(reader.GetOrdinal("NazivArtikla")) ? "" : reader.GetString(reader.GetOrdinal("NazivArtikla")),
                                    KategorijaId = reader.IsDBNull(reader.GetOrdinal("KategorijaId")) ? "" : reader.GetString(reader.GetOrdinal("KategorijaId")),
                                    NazivKategorije = reader.IsDBNull(reader.GetOrdinal("NazivKategorije")) ? "" : reader.GetString(reader.GetOrdinal("NazivKategorije")),
                                    KolZaIzdavanje = reader.IsDBNull(reader.GetOrdinal("KolZaIzdavanje")) ? 0 : reader.GetInt32(reader.GetOrdinal("KolZaIzdavanje")),
                                    Cena = reader.IsDBNull(reader.GetOrdinal("Cena")) ? 0 : reader.GetDecimal(reader.GetOrdinal("Cena")),
                                    CenaSaRabatom = reader.IsDBNull(reader.GetOrdinal("CenaSaRabatom")) ? 0 : Convert.ToDecimal(reader.GetDouble(reader.GetOrdinal("CenaSaRabatom")))
                                });
                            }
                        }
                    }
                }

                if (!cenovnikStavke.Any())
                {
                    _logger.LogInformation("PreuzmiCenovnik: Nema stavki za korisnika {KorisnikId}.", korisnikId);
                    return NotFound("Cenovnik nije pronađen.");
                }

                var excelBytes = GenerateCenovnikExcel(cenovnikStavke, korisnikId);
                return File(excelBytes,
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                            $"cenovnik_{korisnikId}.xlsx");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Greška prilikom preuzimanja cenovnika.");
                return StatusCode(500, $"Greška prilikom preuzimanja cenovnika: {ex.Message}");
            }
        }
        private byte[] GenerateCenovnikExcel(List<CenovnikStavka> stavke, string korisnikId)
        {
            using var workbook = new XLWorkbook();
            string korisnickoIme = User.FindFirst("korisnickoIme")?.Value ?? "Nepoznat";
            var worksheet = workbook.Worksheets.Add("Cenovnik");

            // Naslov
            worksheet.Cell(1, 1).Value = $"Cenovnik za korisnika {korisnickoIme}";
            worksheet.Cell(2, 1).Value = $"Datum dokumenta: {DateTime.Now}";
            worksheet.Range(1, 1, 1, 8).Merge().Style.Font.Bold = true;
            worksheet.Range(2, 1, 2, 8).Merge().Style.Font.Bold = true;

            worksheet.Row(1).Height = 20;
            worksheet.Row(2).Height = 20;

            // Zaglavlje tabele
            worksheet.Cell(3, 1).Value = "Br.";
            worksheet.Cell(3, 2).Value = "Šifra artikla";
            worksheet.Cell(3, 3).Value = "Naziv artikla";
            worksheet.Cell(3, 4).Value = "Šifra klase";
            worksheet.Cell(3, 5).Value = "Naziv klase";
            worksheet.Cell(3, 6).Value = "Kol za izdavanje";
            worksheet.Cell(3, 7).Value = "Cena";
            worksheet.Cell(3, 8).Value = "Cena sa rabatom";

            worksheet.Range(3, 1, 3, 8).Style.Font.Bold = true;
            worksheet.Range(3, 1, 3, 8).Style.Fill.BackgroundColor = XLColor.LightGray;

            int redniBroj = 1;
            int currentRow = 4; 

            foreach (var stavka in stavke)
            {
                worksheet.Cell(currentRow, 1).Value = redniBroj;
                worksheet.Cell(currentRow, 2).Value = stavka.idArtikla;
                worksheet.Cell(currentRow, 3).Value = stavka.NazivArtikla;
                worksheet.Cell(currentRow, 4).Value = stavka.KategorijaId;
                worksheet.Cell(currentRow, 5).Value = stavka.NazivKategorije;
                worksheet.Cell(currentRow, 6).Value = stavka.KolZaIzdavanje;
                worksheet.Cell(currentRow, 7).Value = stavka.Cena;
                worksheet.Cell(currentRow, 8).Value = stavka.CenaSaRabatom;

                currentRow++;
                redniBroj++;
            }
            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        [HttpPost("UpisParametra")]
        public IActionResult UpisParametra([FromBody] WEBParametrizacijaDTO parametar)
        {
            if (string.IsNullOrEmpty(parametar.naziv) ||
               string.IsNullOrEmpty(parametar.vrednost) ||
               string.IsNullOrEmpty(parametar.deskripcija))
            {
                return BadRequest("Sva polja moraju biti popunjena");
            }

            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();

                string proveraQuery = "SELECT COUNT(1) FROM WebParametrizacija WHERE naziv = @naziv";
                using (SqlCommand proveraCMD = new SqlCommand(proveraQuery, conn))
                {
                    proveraCMD.Parameters.AddWithValue("@naziv", parametar.naziv);
                    int postoji = (int)proveraCMD.ExecuteScalar();

                    if (postoji == 0)
                    {
                        string insertQuery = @"INSERT INTO WEBParametrizacija (naziv, vrednost, deskripcija) VALUES (@naziv, @vrednost, @deskripcija);";
                        using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                        {
                            cmd.Parameters.AddWithValue("@naziv", parametar.naziv);
                            cmd.Parameters.AddWithValue("@vrednost", parametar.vrednost);
                            cmd.Parameters.AddWithValue("@deskripcija", parametar.deskripcija);
                            cmd.ExecuteNonQuery();
                        }
                        return Ok("Parametarr uspešno zabeležen");
                    }
                    else
                    {
                        string updateQuery = @"UPDATE WebParametrizacija SET vrednost = @vrednost, deskripcija = @deskripcija WHERE naziv = @naziv;";
                        using (SqlCommand updateCMD = new SqlCommand(updateQuery, conn))
                        {
                            updateCMD.Parameters.AddWithValue("@vrednost", parametar.vrednost);
                            updateCMD.Parameters.AddWithValue("@naziv", parametar.naziv);
                            updateCMD.Parameters.AddWithValue("@deskripcija", parametar.deskripcija);
                            updateCMD.ExecuteNonQuery();
                        }
                        return Ok("Parametar je uspešno ažuriran");
                    }
                }
            }
        }

        // DajSveParametre
        [HttpGet("WEBParametrizacija")]
        public IActionResult WEBParametrizacija()
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string query = "SELECT * FROM WEBParametrizacija";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        var parametri = new List<WEBParametrizacijaDTO>();
                        while (reader.Read())
                        {
                            var parametar = new WEBParametrizacijaDTO
                            {
                                id = reader["id"].GetHashCode(),
                                naziv = reader["naziv"].ToString(),
                                vrednost = reader["vrednost"].ToString(),
                                deskripcija = reader["deskripcija"].ToString()
                            };
                            parametri.Add(parametar);
                        }
                        // Prebaciti kasnije u token jer ovo ide korisniku u lokalnu memoriju pa da ne cita podatke
                        return Ok(parametri);
                    }
                }
            }
        }

        [HttpPost("VratiLozinku")]
        public async Task<IActionResult> VratiLozinku(string email)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();

                string? korisnikId = null;

                // Ako je nalog partner
                string query = @"SELECT IdKorisnika FROM LoginPodaci WHERE KorisnickoIme = @korisnickoIme";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@korisnickoIme", email);

                    var result = cmd.ExecuteScalar();
                    if (result != null)
                        korisnikId = Convert.ToString(result);
                }

                // Ako je nalog korisnik, a ne partner
                if (korisnikId == null)
                {
                    string korisnik = @"SELECT IdKorisnika FROM PartnerKorisnici WHERE Email = @korisnickoIme";
                    using (SqlCommand komanda = new SqlCommand(korisnik, conn))
                    {
                        komanda.Parameters.AddWithValue("@korisnickoIme", email);

                        var result = komanda.ExecuteScalar();
                        if (result != null)

                            korisnikId = Convert.ToString(result);
                    }
                }

                if (korisnikId == null)
                    return NotFound("Nalog nije pronađen");

                // Generisanje tokena
                var token = Guid.NewGuid().ToString();
                var insertTokenCmd = new SqlCommand(@"INSERT INTO WEBVerifikacija (Token, IdPartnera, DatumIsteka)
                    VALUES (@Token, @IdPartnera, @DatumIsteka)", conn);

                insertTokenCmd.Parameters.AddWithValue("@Token", token);
                insertTokenCmd.Parameters.AddWithValue("@IdPartnera", korisnikId);
                insertTokenCmd.Parameters.AddWithValue("@DatumIsteka", DateTime.UtcNow.AddHours(24));

                await insertTokenCmd.ExecuteNonQueryAsync();

                // Slanje email-a korisniku
                string ip = await _httpClient.GetStringAsync("https://api.ipify.org");
                string link = $"http://{ip}:3001/resetlozinke?token={token}"; // url sajta do postavljanja lozinke
                //string link = $"http://localhost:3000" + $"/resetlozinke?token={token}"; // url sajta do postavljanja lozinke

                string body = $@"
                <p>Poštovani,</p>
                <p>Da biste povratili svoj WEB nalog i postavili novu lozinku, kliknite na sledeći link:</p>
                <p><a href='{link}' style='background-color: #007bff; color: white; padding: 10px 15px; text-decoration: none; border-radius: 5px;'>Resetuj lozinku</a></p>
                <p>Link za resetovanje lozinke važi 24 sata.</p>
                <br/>
                <p>S poštovanjem,<br/>Dabel.rs</p>";

                await _emailSender.SendEmailAsync(email, "Reset lozinke", body);

                return Ok(new { poruka = "Link za reset lozinke je poslat na vašu email adresu." });
            }
        }

    }
}
