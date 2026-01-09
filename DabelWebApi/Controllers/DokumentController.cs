using DabelWebApi.DTO;
using DabelWebApi.DTO.SyncDTO;
using DabelWebApi.Services;
using Ghostscript.NET;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System.ComponentModel;
using System.Data;
using System.Data.SqlTypes;
using System.Net.Http.Headers;
using System.Reflection;
using System.Text;
using System.Text.Json;

namespace DabelWebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DokumentController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<DokumentController> _logger;
        private readonly PosaljiNarudzbenicu _posaljiNarudzbenicu;
        private readonly ICeneServis _ceneServis;

        public DokumentController(IConfiguration configuration, ILogger<DokumentController> logger, 
            PosaljiNarudzbenicu posaljiNarudzbenicu, ICeneServis cenaService)
        {
            _configuration = configuration;
            _logger = logger;
            _posaljiNarudzbenicu = posaljiNarudzbenicu;
            _ceneServis = cenaService;
        }

        [HttpPost("UpisiDokument")]
        public async Task<IActionResult> UpisiDokumentAsync([FromBody] DokumentDTO dokument)
        {
            if (string.IsNullOrEmpty(dokument.Tip) ||
                string.IsNullOrEmpty(dokument.IdPartnera) ||
                string.IsNullOrEmpty(dokument.IdKomercijaliste) ||
                string.IsNullOrEmpty(dokument.IdKorisnika))
            {
                return BadRequest("Sva polja moraju biti popunjena");
            }
            string konekcija = _configuration.GetConnectionString("DefaultConnection");


            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();

                int brojDokumenta;
                double cena = 0;

                // Provera finansijske karte partnera
                string proveraFinKarte = @"SELECT PristigloNaNaplatu FROM FinKarta WHERE IdPartnera = @idPartnera";

                using (SqlCommand finKartaCMD = new SqlCommand(proveraFinKarte, conn))
                {
                    finKartaCMD.Parameters.AddWithValue("@idPartnera", dokument.IdPartnera);
                    object TrenutnoZaduzenjeObj = finKartaCMD.ExecuteScalar();

                    if (TrenutnoZaduzenjeObj != null && TrenutnoZaduzenjeObj != DBNull.Value)
                    {
                        decimal TrenutnoZaduzenje = Convert.ToDecimal(TrenutnoZaduzenjeObj);
                        if (TrenutnoZaduzenje > 0)
                        {
                            return BadRequest("Partner ima blokadu na finansijskoj karti zbog neizmirenih obaveza.");
                        }
                    }
                }

                // Vadimo cenu iz baze
                var stavkeDokumentaMap = dokument.StavkeDokumenata.ToDictionary(stavka => stavka.IdArtikla, stavka => stavka);

                string artIn = "";
                List<string> artikli = new List<string>();
                foreach (var artikal in dokument.StavkeDokumenata)
                {
                    artIn += $"'{artikal.IdArtikla}',";
                }
                artIn = artIn.TrimEnd(',');

                List<string> rezultat = new List<string>();

                string proveriAsortiman = @"select distinct * from PartnerAsortiman where artikal in (%S) and Partner = @Partner";
                string dajAkciju = @"SELECT distinct IdArtikla,Cena from Akcije where Akcije.partner = @Partner and IdArtikla in (%S)";
                string dajRegularnuCenu = @"SELECT distinct IdArtikla,Cena from ArtikalCena where IdArtikla in (@Artikli)";
                List<StavkaDTO> osnovneCene = new List<StavkaDTO>();
                List<StavkaDTO> akcijskeCene = new List<StavkaDTO>();

                using (SqlCommand cmdGetAkciju = conn.CreateCommand())
                {
                    cmdGetAkciju.CommandText = dajAkciju.Replace("%S", artIn);
                    cmdGetAkciju.Parameters.AddWithValue("@Partner", dokument.IdPartnera);
                    using (SqlDataReader reader = cmdGetAkciju.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            StavkaDTO stavka = new StavkaDTO
                            {
                                IdArtikla = reader.GetString(reader.GetOrdinal("IdArtikla")),
                                Cena = reader.GetDouble(reader.GetOrdinal("Cena"))
                            };
                            string idArtikla = reader.GetString(reader.GetOrdinal("IdArtikla"));
                            akcijskeCene.Add(stavka);
                        }
                    }
                }


                using (SqlCommand cmdGetCena = conn.CreateCommand())
                {
                    cmdGetCena.CommandText = dajRegularnuCenu.Replace("@Artikli", artIn);

                    using (SqlDataReader reader = cmdGetCena.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            StavkaDTO stavka = new StavkaDTO
                            {
                                IdArtikla = reader.GetString(reader.GetOrdinal("IdArtikla")),
                                Cena = reader.GetDouble(reader.GetOrdinal("Cena"))
                            };
                            string idArtikla = reader.GetString(reader.GetOrdinal("IdArtikla"));
                            osnovneCene.Add(stavka);
                        }
                    }
                }

                //List<StavkaDTO> osnovneCene = new List<StavkaDTO>();
                //List<StavkaDTO> akcijskeCene = new List<StavkaDTO>();
                //ovde upadamo
                List<string> listaArtikala = new List<string>();
                foreach (var e in dokument.StavkeDokumenata) { 
                    listaArtikala.Add(e.IdArtikla);
                }
                List<Cena> cene = await _ceneServis.DajCenuAsync(dokument.IdPartnera, listaArtikala);
                foreach (var oCena in osnovneCene) { 
                    foreach (var c in cene)
                    {
                        if(oCena.IdArtikla == c.idArtikla)
                        {
                            oCena.Cena = c.OsnovnaCena;
                        }
                    }
                }
                foreach (var aCena in akcijskeCene)
                {
                    foreach (var c in cene)
                    {
                        if (aCena.IdArtikla == c.idArtikla)
                        {
                            if (c.Kolicina >= aCena.Kolicina) aCena.Cena = c.AkcijskaCena;
                        }
                    }
                }
                foreach (var stavka in dokument.StavkeDokumenata)
                {
                    // Proveri da li postoji akcijska cena
                    var akcijskaCena = akcijskeCene.FirstOrDefault(a => a.IdArtikla == stavka.IdArtikla);
                    if (akcijskaCena != null)
                    {
                        cena = akcijskaCena.Cena;
                    }
                    else
                    {
                        // Ako nema akcijske cene, uzmi osnovnu cenu
                        var osnovnaCena = osnovneCene.FirstOrDefault(o => o.IdArtikla == stavka.IdArtikla);
                        if (osnovnaCena != null)
                        {
                            cena = osnovnaCena.Cena;
                        }
                        else
                        {
                            return BadRequest($"Artikal {stavka.IdArtikla} nema definisanu cenu.");
                        }
                    }
                    // Ažuriraj cenu u stavci dokumenta
                    stavka.Cena = cena;
                }

                string insertDokumentQuery = @"
            INSERT INTO Dokument (Tip, IdPartnera, DatumDokumenta, DatumVazenja, IdKomercijaliste, Lokacija, Napomena, Status, Dostava, IdKorisnika, Valuta)
            VALUES (@Tip, @IdPartnera, GETDATE(), @DatumVazenja, @IdKomercijaliste, @Lokacija, @Napomena, @Status, @Dostava, @IdKorisnika, @Valuta);
            SELECT CAST(SCOPE_IDENTITY() AS int);";

                string insertStavkaQuery = @"
            INSERT INTO StavkeDokumenta (BrojDokumenta, IdArtikla, NazivArtikla, Cena, JM, OriginalnaCena, Kolicina, PDV, UkupnaCena)
            VALUES (@BrojDokumenta, @IdArtikla, @NazivArtikla, @Cena, @JM, @OriginalnaCena, @Kolicina, @PDV, @UkupnaCena);";

                string insertIstorijaKupovineQuery = @"
            INSERT INTO IstorijaKupovine (IdArtikla, IdPartnera, DatumPoslednjeKupovine, Kolicina)
            VALUES (@IdArtikla, @IdPartnera, @DatumPoslednjeKupovine, @Kolicina);";

                string updateSkladisteQuery = @"
            UPDATE ArtikalSkladiste
            SET Kolicina = CAST(CAST(Kolicina AS int) - @Kolicina AS nvarchar)
            WHERE IdArtikla = @IdArtikla;";

                string datumVazenjaDok = @"SELECT valuta FROM Partner where IdPartnera = @idPartnera";
                int datumIsteka;

                using (var datumCMD = new SqlCommand(datumVazenjaDok, conn))
                {
                    datumCMD.Parameters.AddWithValue("@idPartnera", dokument.IdPartnera);
                    datumIsteka = (int)datumCMD.ExecuteScalar();
                }

                // Ubaci Dokument i dohvati generisani BrojDokumenta
                using (SqlCommand cmd = new SqlCommand(insertDokumentQuery, conn))
                {

                    // Izvuci iz partnera koliko moze dana biti zaduzen
                    DateTime datumVazenja = DateTime.Now.AddDays(datumIsteka);

                    cmd.Parameters.AddWithValue("@Tip", dokument.Tip);
                    cmd.Parameters.AddWithValue("@IdPartnera", dokument.IdPartnera);
                    cmd.Parameters.AddWithValue("@IdKorisnika", dokument.IdKorisnika);
                    cmd.Parameters.AddWithValue("@DatumVazenja", datumVazenja);
                    cmd.Parameters.AddWithValue("@IdKomercijaliste", dokument.IdKomercijaliste);
                    cmd.Parameters.AddWithValue("@Lokacija", dokument.Lokacija);
                    cmd.Parameters.AddWithValue("@Napomena", dokument.napomena);
                    cmd.Parameters.AddWithValue("@Status", 0); // Status '0' znaci da je dokument u obradi
                    cmd.Parameters.AddWithValue("@Dostava", dokument.Dostava);
                    cmd.Parameters.AddWithValue("@Valuta", dokument.Valuta);

                    brojDokumenta = (int)cmd.ExecuteScalar();
                }

                // Izvuci rabat partnera
                int rabatPartnera = 0;

                string rabatPartneraString = @"SELECT Rabat FROM Rabat WHERE IdPartnera = @idPartnera";
                using (SqlCommand partnerRabatCMD = new SqlCommand(rabatPartneraString, conn))
                {
                    partnerRabatCMD.Parameters.AddWithValue("@idPartnera", dokument.IdPartnera);
                    object rabatRezultat = partnerRabatCMD.ExecuteScalar();

                    if (rabatRezultat != null && rabatRezultat != DBNull.Value)
                    {
                        rabatPartnera = Convert.ToInt32(rabatRezultat);
                    }
                }

                decimal ukupnoTrenutnoZaduzenje = 0;
                // Ubaci stavke sa dobijenim BrojDokumenta
                foreach (var stavka in dokument.StavkeDokumenata)
                {
                    using (SqlCommand stavkaCmd = new SqlCommand(insertStavkaQuery, conn))
                    {
                        var akcijskaCena = akcijskeCene.FirstOrDefault(a => a.IdArtikla == stavka.IdArtikla);
                        bool stavkaImaAkciju = false;

                        if (akcijskaCena != null)
                        {
                            stavka.Cena = akcijskaCena.Cena;
                            stavkaImaAkciju = true;
                        }
                        else
                        {
                            var osnovnaCena = osnovneCene.FirstOrDefault(o => o.IdArtikla == stavka.IdArtikla);
                            if (osnovnaCena != null)
                            {
                                stavka.Cena = osnovnaCena.Cena;
                            }
                            else
                            {
                                return BadRequest($"Artikal {stavka.IdArtikla} nema definisanu cenu.");
                            }
                        }

                        decimal pdvProcenat = Convert.ToDecimal(stavka.PDV);
                        decimal cenaSaRabatom = 0;
                        decimal cenaSaPDV = 0;

                        if (stavkaImaAkciju)
                        {
                            cenaSaRabatom = (decimal)stavka.Cena;
                            cenaSaPDV = cenaSaRabatom * (1 + (decimal)pdvProcenat / 100);
                        }
                        else
                        {
                            cenaSaRabatom = (decimal)stavka.Cena * ((100 - (decimal)rabatPartnera) / 100);
                            cenaSaPDV = cenaSaRabatom * (1 + (decimal)pdvProcenat / 100);
                        }

                        ukupnoTrenutnoZaduzenje += cenaSaPDV * (decimal)stavka.Kolicina;

                        stavkaCmd.Parameters.AddWithValue("@BrojDokumenta", brojDokumenta);
                        stavkaCmd.Parameters.AddWithValue("@IdArtikla", stavka.IdArtikla);
                        stavkaCmd.Parameters.AddWithValue("@NazivArtikla", stavka.NazivArtikla);
                        stavkaCmd.Parameters.AddWithValue("@Cena", cenaSaRabatom);
                        stavkaCmd.Parameters.AddWithValue("@OriginalnaCena", stavka.Cena); // Cena artikla iz baze
                        stavkaCmd.Parameters.AddWithValue("@Kolicina", stavka.Kolicina);
                        stavkaCmd.Parameters.AddWithValue("@PDV", stavka.PDV);
                        stavkaCmd.Parameters.AddWithValue("@UkupnaCena", cenaSaPDV * (decimal)stavka.Kolicina);
                        stavkaCmd.Parameters.AddWithValue("@JM", stavka.JM);

                        stavkaCmd.ExecuteNonQuery();
                    }

                    using (SqlCommand istorijaCmd = new SqlCommand(insertIstorijaKupovineQuery, conn))
                    {
                        istorijaCmd.Parameters.AddWithValue("@IdArtikla", stavka.IdArtikla);
                        istorijaCmd.Parameters.AddWithValue("@IdPartnera", dokument.IdPartnera);
                        istorijaCmd.Parameters.AddWithValue("@DatumPoslednjeKupovine", DateTime.Now);
                        istorijaCmd.Parameters.AddWithValue("@Kolicina", stavka.Kolicina);

                        istorijaCmd.ExecuteNonQuery();
                    }

                    using (SqlCommand updateSkladisteCmd = new SqlCommand(updateSkladisteQuery, conn))
                    {
                        updateSkladisteCmd.Parameters.AddWithValue("@Kolicina", Convert.ToInt32(stavka.Kolicina));
                        updateSkladisteCmd.Parameters.AddWithValue("@IdArtikla", stavka.IdArtikla);

                        int affectedRows = updateSkladisteCmd.ExecuteNonQuery();

                        if (affectedRows == 0)
                        {
                            return BadRequest($"Artikal {stavka.IdArtikla} nije pronađen na lokaciji {dokument.Lokacija}.");
                        }
                    }
                }

                if (dokument.Dostava != 0)
                {
                    string updateFinKartaQuery = @"
                            UPDATE FinKarta
                            SET TrenutnoZaduzenje = ISNULL(TrenutnoZaduzenje, 0) + @UkupnoTrenutnoZaduzenje + @Dostava
                            WHERE IdPartnera = @IdPartnera;";

                    using (SqlCommand updateFinCmd = new SqlCommand(updateFinKartaQuery, conn))
                    {
                        updateFinCmd.Parameters.AddWithValue("@UkupnoTrenutnoZaduzenje", ukupnoTrenutnoZaduzenje);
                        updateFinCmd.Parameters.AddWithValue("@Dostava", dokument.Dostava);
                        updateFinCmd.Parameters.AddWithValue("@IdPartnera", dokument.IdPartnera);

                        updateFinCmd.ExecuteNonQuery();
                    }
                }
                else
                {
                    string updateFinKartaQuery = @"
                            UPDATE FinKarta
                            SET TrenutnoZaduzenje = ISNULL(TrenutnoZaduzenje, 0) + @UkupnoTrenutnoZaduzenje
                            WHERE IdPartnera = @IdPartnera;";

                    using (SqlCommand updateFinCmd = new SqlCommand(updateFinKartaQuery, conn))
                    {
                        updateFinCmd.Parameters.AddWithValue("@UkupnoTrenutnoZaduzenje", ukupnoTrenutnoZaduzenje);
                        updateFinCmd.Parameters.AddWithValue("@IdPartnera", dokument.IdPartnera);

                        updateFinCmd.ExecuteNonQuery();
                    }
                }

                //Upis u dabel
                var handler = new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
                };
                var client = new HttpClient(handler);

                var loginPayload = new
                {
                    KorisnickoIme = "danilo.d@dabel.rs",
                    lozinka = "DabelTest123!!!321323"
                };

                var content = new StringContent(JsonSerializer.Serialize(loginPayload), Encoding.UTF8, "application/json");

                var response = await client.PostAsync($"{_configuration["ApiUrl:DabelApi"]}/api/v2/Logovanje/DohvatiToken", content);
                response.EnsureSuccessStatusCode();

                var jsonToken = await response.Content.ReadAsStringAsync();
                var token = JsonDocument.Parse(jsonToken).RootElement.GetProperty("token").GetString();

                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
                DokumentZaDabelDTO dok2 = new DokumentZaDabelDTO();
                dok2.partner = dokument.IdPartnera;
                dok2.napomena = dokument.napomena;
                dok2.mestoIsporuke = dokument.Lokacija;
                dok2.komercijalistaId = dokument.IdPartnera;
                dok2.valuta = dokument.Valuta;
                foreach (var item in dokument.StavkeDokumenata)
                {
                    decimal pdvProcenat = Convert.ToDecimal(item.PDV);
                    decimal cenaSaRabatomIPDV = (decimal)item.Cena * ((100 - (decimal)rabatPartnera) / 100) * (1 + pdvProcenat / 100); // Cena artikla sa rabatom

                    DabelDokumentStavkeDTO st = new DabelDokumentStavkeDTO();
                    st.artikal = item.IdArtikla;
                    st.kolicina = item.Kolicina;
                    st.cena = cenaSaRabatomIPDV;
                    dok2.stavke.Add(st);
                }
                var content2 = new StringContent(JsonSerializer.Serialize(dok2), Encoding.UTF8, "application/json");
                var nar = $"{_configuration["ApiUrl:DabelApi"]}/api/v2/Dokument/Narudzbenica";
                var response2 = await client.PostAsync(nar, content2);
                response2.EnsureSuccessStatusCode();

                var jsonToken2 = await response2.Content.ReadAsStringAsync();
                var refid = Convert.ToInt64(jsonToken2.Split("(")[0]);
                if (response2.IsSuccessStatusCode)
                {
                    // update da vise dok. nije na cekanju vec je obradjen ( sa statusa 0 na status 1 ) 
                    string updateStatusQuery = "UPDATE Dokument SET Status = 1, RefId = @refId WHERE BrojDokumenta = @BrojDokumenta";
                    using (SqlCommand cmdUpdateStatus = new SqlCommand(updateStatusQuery, conn))
                    {
                        cmdUpdateStatus.Parameters.AddWithValue("@BrojDokumenta", brojDokumenta);
                        cmdUpdateStatus.Parameters.AddWithValue("@refId", refid);
                        cmdUpdateStatus.ExecuteNonQuery();
                    }
                    //Slanje cele narudzbenice na email adresu korisnika
                    _posaljiNarudzbenicu.PosaljiAsync(dokument, brojDokumenta);
                    return Ok(dokument);
                }
                else return BadRequest("Dokument nije upisan");
            }
        }

        [HttpGet("DajDokumentPoBroju")]
        public IActionResult DajDokumentPoBroju(string? brojDokumenta, string idPartnera, string idKorisnika)
        {
            if (string.IsNullOrEmpty(idPartnera) || string.IsNullOrEmpty(idKorisnika))
                return BadRequest("Morate uneti idPartnera i idKorisnika.");

            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            var dokument = new DokumentDTO();
            bool fallbackNaPoslednji = false;

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();
                SqlDataReader reader = null;
                if (!string.IsNullOrEmpty(brojDokumenta))
                {

                    string queryDokument = "SELECT Dokument.* FROM Dokument LEFT JOIN LoginPodaci on LoginPodaci.Partner = Dokument.IdPartnera " +
                        "WHERE BrojDokumenta = @BrojDokumenta AND IdPartnera = @idPartnera AND LoginPodaci.IdKorisnika = @idKorisnika";
                    using (SqlCommand cmd = new SqlCommand(queryDokument, conn))
                    {
                        cmd.Parameters.AddWithValue("@BrojDokumenta", brojDokumenta);
                        cmd.Parameters.AddWithValue("@idPartnera", idPartnera);
                        cmd.Parameters.AddWithValue("@idKorisnika", idKorisnika);
                        reader = cmd.ExecuteReader();
                        if (reader.Read())
                        {
                            dokument.BrojDokumenta = reader.GetInt32(reader.GetOrdinal("BrojDokumenta"));
                            dokument.Tip = reader.GetString(reader.GetOrdinal("Tip"));
                            dokument.IdPartnera = reader.GetString(reader.GetOrdinal("IdPartnera"));
                            dokument.DatumDokumenta = reader.GetDateTime(reader.GetOrdinal("DatumDokumenta"));
                            dokument.DatumVazenja = reader["DatumVazenja"] != DBNull.Value ? Convert.ToDateTime(reader["DatumVazenja"]) : DateTime.MinValue;
                            dokument.IdKomercijaliste = reader.GetString(reader.GetOrdinal("IdKomercijaliste"));
                            dokument.napomena = reader.GetString(reader.GetOrdinal("Napomena"));
                            dokument.Lokacija = reader.GetString(reader.GetOrdinal("Lokacija"));
                            dokument.Status = reader.GetInt32(reader.GetOrdinal("Status"));
                            dokument.Dostava = reader.IsDBNull(reader.GetOrdinal("Dostava")) ? null : reader.GetInt32(reader.GetOrdinal("Dostava"));
                            reader.Close();
                        }
                        else
                        {
                            reader.Close();
                            fallbackNaPoslednji = true;
                        }
                    }
                }
                else
                {
                    fallbackNaPoslednji = true;
                }

                if (fallbackNaPoslednji)
                {
                    string queryPoslednji = "SELECT TOP 1 * FROM Dokument WHERE IdPartnera = @idPartnera ORDER BY DatumDokumenta DESC";
                    using (SqlCommand cmdPoslednji = new SqlCommand(queryPoslednji, conn))
                    {
                        cmdPoslednji.Parameters.AddWithValue("@idPartnera", idPartnera);

                        using (SqlDataReader poslednjiReader = cmdPoslednji.ExecuteReader())
                        {
                            if (poslednjiReader.Read())
                            {
                                dokument.BrojDokumenta = poslednjiReader.GetInt32(poslednjiReader.GetOrdinal("BrojDokumenta"));
                                dokument.Tip = poslednjiReader.GetString(poslednjiReader.GetOrdinal("Tip"));
                                dokument.IdPartnera = poslednjiReader.GetString(poslednjiReader.GetOrdinal("IdPartnera"));
                                dokument.DatumDokumenta = poslednjiReader["DatumDokumenta"] != DBNull.Value ? Convert.ToDateTime(poslednjiReader["DatumDokumenta"]) : DateTime.MinValue;
                                dokument.DatumVazenja = poslednjiReader["DatumVazenja"] != DBNull.Value ? Convert.ToDateTime(poslednjiReader["DatumVazenja"]) : DateTime.MinValue;
                                dokument.IdKomercijaliste = poslednjiReader.GetString(poslednjiReader.GetOrdinal("IdKomercijaliste"));
                                dokument.Lokacija = poslednjiReader.GetString(poslednjiReader.GetOrdinal("Lokacija"));
                                dokument.napomena = poslednjiReader.GetString(poslednjiReader.GetOrdinal("Napomena"));
                                dokument.Status = poslednjiReader.GetInt32(poslednjiReader.GetOrdinal("Status"));
                                dokument.Dostava = poslednjiReader.IsDBNull(poslednjiReader.GetOrdinal("Dostava")) ? null : poslednjiReader.GetInt32(poslednjiReader.GetOrdinal("Dostava"));
                            }
                            else
                            {
                                return NotFound("Nema nijedan dokument za datog partnera.");
                            }
                        }
                    }
                }

                // Uzimanje stavki dokumenta
                string queryStavke = "SELECT * FROM StavkeDokumenta WHERE BrojDokumenta = @BrojDokumenta";
                using (SqlCommand cmdStavke = new SqlCommand(queryStavke, conn))
                {
                    cmdStavke.Parameters.AddWithValue("@BrojDokumenta", dokument.BrojDokumenta);

                    using (SqlDataReader stavkeReader = cmdStavke.ExecuteReader())
                    {
                        while (stavkeReader.Read())
                        {
                            string kolicinaStr = Convert.ToString(stavkeReader["Kolicina"]);
                            int kolicina = 0;
                            int.TryParse(kolicinaStr, out kolicina);

                            var stavka = new StavkeDokumentaDTO
                            {
                                Id = stavkeReader.GetInt32(stavkeReader.GetOrdinal("Id")),
                                BrojDokumenta = stavkeReader.GetInt32(stavkeReader.GetOrdinal("BrojDokumenta")),
                                IdArtikla = stavkeReader.GetString(stavkeReader.GetOrdinal("IdArtikla")),
                                NazivArtikla = stavkeReader.IsDBNull(stavkeReader.GetOrdinal("NazivArtikla")) ? "" : stavkeReader.GetString(stavkeReader.GetOrdinal("NazivArtikla")),
                                Cena = Convert.ToDouble(stavkeReader["Cena"]),
                                JM = stavkeReader.IsDBNull(stavkeReader.GetOrdinal("JM")) ? "" : stavkeReader.GetString(stavkeReader.GetOrdinal("JM")),
                                OriginalnaCena = Convert.ToDouble(stavkeReader["OriginalnaCena"]),
                                Kolicina = kolicina,
                                PDV = stavkeReader.IsDBNull(stavkeReader.GetOrdinal("PDV")) ? "" : stavkeReader.GetString(stavkeReader.GetOrdinal("PDV")),
                                UkupnaCena = Convert.ToDouble(stavkeReader["UkupnaCena"])
                            };

                            dokument.StavkeDokumenata.Add(stavka);
                        }
                    }
                }

                conn.Close();
            }

            if (fallbackNaPoslednji)
            {
                return Ok(new
                {
                    Poruka = "Vraćen je poslednji dokument jer broj dokumenta nije prosleđen ili nije pronađen.",
                    Dokument = dokument
                });
            }

            return Ok(dokument);
        }



        [HttpGet("DajDokumentePoPartneru")]
        public IActionResult DajDokumentePoPartneru(string idPartnera, string idKorisnika)
        {
            if (string.IsNullOrEmpty(idPartnera))
                return BadRequest("Morate uneti ID partnera");

            if(string.IsNullOrEmpty(idKorisnika))
                return BadRequest("Morate uneti ID korisnika");

            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            var dokumenti = new List<DokumentDTO>();

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();

                string queryDokumenti = @"SELECT * FROM Dokument WHERE IdPartnera = @IdPartnera AND IdKorisnika = @IdKorisnika";

                using (SqlCommand cmd = new SqlCommand(queryDokumenti, conn))
                {
                    cmd.Parameters.AddWithValue("@IdPartnera", idPartnera);
                    cmd.Parameters.AddWithValue("@IdKorisnika", idKorisnika);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var dokument = new DokumentDTO
                            {
                                Tip = reader.IsDBNull(reader.GetOrdinal("Tip")) ? null : reader.GetString(reader.GetOrdinal("Tip")),
                                IdPartnera = reader.IsDBNull(reader.GetOrdinal("IdPartnera")) ? null : reader.GetString(reader.GetOrdinal("IdPartnera")),
                                BrojDokumenta = reader.IsDBNull(reader.GetOrdinal("BrojDokumenta")) ? 0 : reader.GetInt32(reader.GetOrdinal("BrojDokumenta")),
                                DatumDokumenta = reader.IsDBNull(reader.GetOrdinal("DatumDokumenta")) ? DateTime.MinValue : reader.GetDateTime(reader.GetOrdinal("DatumDokumenta")),
                                DatumVazenja = reader.IsDBNull(reader.GetOrdinal("DatumVazenja")) ? DateTime.MinValue : reader.GetDateTime(reader.GetOrdinal("DatumVazenja")),
                                IdKomercijaliste = reader.IsDBNull(reader.GetOrdinal("IdKomercijaliste")) ? null : reader.GetString(reader.GetOrdinal("IdKomercijaliste")),
                                Lokacija = reader.IsDBNull(reader.GetOrdinal("Lokacija")) ? null : reader.GetString(reader.GetOrdinal("Lokacija")),
                                napomena = reader.IsDBNull(reader.GetOrdinal("Napomena")) ? null : reader.GetString(reader.GetOrdinal("Napomena")),
                                Status = reader.IsDBNull(reader.GetOrdinal("Status")) ? null : reader.GetInt32(reader.GetOrdinal("Status")),
                                Dostava = reader.IsDBNull(reader.GetOrdinal("Dostava")) ? null : reader.GetInt32(reader.GetOrdinal("Dostava")),
                                StavkeDokumenata = new List<StavkeDokumentaDTO>()
                            };

                            dokumenti.Add(dokument);
                        }
                    }
                }

                // Za svaku fakturu dohvatiti stavke
                foreach (var dokument in dokumenti)
                {
                    string queryStavke = "SELECT Id, IdArtikla, NazivArtikla, Cena, OriginalnaCena, Kolicina, PDV, UkupnaCena, JM FROM StavkeDokumenta WHERE BrojDokumenta = @BrojDokumenta";

                    using (SqlCommand cmdStavke = new SqlCommand(queryStavke, conn))
                    {
                        cmdStavke.Parameters.AddWithValue("@BrojDokumenta", dokument.BrojDokumenta);

                        using (SqlDataReader reader = cmdStavke.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var stavka = new StavkeDokumentaDTO
                                {
                                    Id = reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
                                    IdArtikla = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    NazivArtikla = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                                    Cena = reader.IsDBNull(3) ? 0 : reader.GetDouble(reader.GetOrdinal("Cena")),
                                    OriginalnaCena = reader.IsDBNull(4) ? 0 : reader.GetDouble(reader.GetOrdinal("OriginalnaCena")),
                                    Kolicina = reader.IsDBNull(5) ? 0 : reader.GetDouble(5),
                                    PDV = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                                    UkupnaCena = reader.IsDBNull(7) ? 0 : reader.GetDouble(reader.GetOrdinal("UkupnaCena")),
                                    JM = reader.IsDBNull(8) ? string.Empty : reader.GetString(8),

                                };

                                dokument.StavkeDokumenata.Add(stavka);
                            }
                        }
                    }
                }

                conn.Close();
            }

            return Ok(dokumenti);
        }

        [HttpGet("DajRezervacije")]
        public IActionResult DajRezervacije(string idPartnera)
        {
            if (string.IsNullOrEmpty(idPartnera))
                return BadRequest("Morate uneti ID partnera");

            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            var dokumenti = new List<DokumentDTO>();

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();

                string queryDokumenti = @"SELECT * FROM Dokument WHERE Tip = 'Rezervacija' AND IdPartnera = @IdPartnera";

                using (SqlCommand cmd = new SqlCommand(queryDokumenti, conn))
                {
                    cmd.Parameters.AddWithValue("@IdPartnera", idPartnera);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var dokument = new DokumentDTO
                            {
                                Tip = reader.IsDBNull(reader.GetOrdinal("Tip")) ? null : reader.GetString(reader.GetOrdinal("Tip")),
                                IdPartnera = reader.IsDBNull(reader.GetOrdinal("IdPartnera")) ? null : reader.GetString(reader.GetOrdinal("IdPartnera")),
                                BrojDokumenta = reader.IsDBNull(reader.GetOrdinal("BrojDokumenta")) ? 0 : reader.GetInt32(reader.GetOrdinal("BrojDokumenta")),
                                DatumDokumenta = reader.IsDBNull(reader.GetOrdinal("DatumDokumenta")) ? DateTime.MinValue : reader.GetDateTime(reader.GetOrdinal("DatumDokumenta")),
                                DatumVazenja = reader.IsDBNull(reader.GetOrdinal("DatumVazenja")) ? DateTime.MinValue : reader.GetDateTime(reader.GetOrdinal("DatumVazenja")),
                                IdKomercijaliste = reader.IsDBNull(reader.GetOrdinal("IdKomercijaliste")) ? null : reader.GetString(reader.GetOrdinal("IdKomercijaliste")),
                                Lokacija = reader.IsDBNull(reader.GetOrdinal("Lokacija")) ? null : reader.GetString(reader.GetOrdinal("Lokacija")),
                                napomena = reader.IsDBNull(reader.GetOrdinal("Napomena")) ? null : reader.GetString(reader.GetOrdinal("Napomena")),
                                StavkeDokumenata = new List<StavkeDokumentaDTO>()
                            };

                            dokumenti.Add(dokument);
                        }
                    }
                }

                // Za svaku fakturu dohvatiti stavke
                foreach (var dokument in dokumenti)
                {
                    string queryStavke = "SELECT Id, IdArtikla, NazivArtikla, Cena, OriginalnaCena, Kolicina, PDV, UkupnaCena FROM StavkeDokumenta WHERE BrojDokumenta = @BrojDokumenta";

                    using (SqlCommand cmdStavke = new SqlCommand(queryStavke, conn))
                    {
                        cmdStavke.Parameters.AddWithValue("@BrojDokumenta", dokument.BrojDokumenta);

                        using (SqlDataReader reader = cmdStavke.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var stavka = new StavkeDokumentaDTO
                                {
                                    Id = reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
                                    IdArtikla = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                    NazivArtikla = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                                    Cena = reader.IsDBNull(3) ? 0 : Convert.ToDouble(reader["Cena"]),
                                    OriginalnaCena = reader.IsDBNull(4) ? 0 : Convert.ToDouble(reader["OriginalnaCena"]),
                                    Kolicina = reader.IsDBNull(5) ? 0 : Convert.ToInt32(reader.GetString(5)),
                                    PDV = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                                    UkupnaCena = reader.IsDBNull(7) ? 0 : Convert.ToDouble(reader["UkupnaCena"]),
                                    BrojDokumenta = (int)dokument.BrojDokumenta
                                };

                                dokument.StavkeDokumenata.Add(stavka);
                            }
                        }
                    }
                }

                conn.Close();
            }

            return Ok(dokumenti);
        }

        [HttpPut("OpozoviDokument")]
        public IActionResult OpozoviDokument([FromBody] OpozivDTO zahtev)
        {
            if (zahtev == null || zahtev.BrojDokumenta == 0)
                return BadRequest("Nevažeći zahtev za opoziv.");

            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            /// IMPLEMENTIRATI FINANSIJSKU KARTU UKOLIKO BUDE SISTEM KORISCEN

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();

                // 1. Provera da li dokument postoji i da li je već opozvan
                string proveraUpit = "SELECT Status FROM Dokument WHERE BrojDokumenta = @BrojDokumenta AND Tip = 'narudzbenica'";
                int status = -1; // '-1' stavljamo je je null ili '0' pocetno stanje

                using (SqlCommand cmdProvera = new SqlCommand(proveraUpit, conn))
                {
                    cmdProvera.Parameters.AddWithValue("@BrojDokumenta", zahtev.BrojDokumenta);
                    using (SqlDataReader reader = cmdProvera.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            status = Convert.ToInt32(reader["Status"]);
                        }
                        else
                        {
                            return NotFound("Dokument nije pronađen.");
                        }
                    }
                }

                if (status == 4)
                    return BadRequest("Dokument je već opozvan.");

                // 2. Dohvati sve stavke dokumenta
                var stavke = new List<(string IdArtikla, int Kolicina)>();
                string stavkeQuery = "SELECT IdArtikla, Kolicina FROM StavkeDokumenta WHERE BrojDokumenta = @BrojDokumenta";

                using (SqlCommand cmdStavke = new SqlCommand(stavkeQuery, conn))
                {
                    cmdStavke.Parameters.AddWithValue("@BrojDokumenta", zahtev.BrojDokumenta);
                    using (SqlDataReader reader = cmdStavke.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string idArtikla = reader["IdArtikla"].ToString();
                            int kolicina = Convert.ToInt32(reader["Kolicina"]);
                            stavke.Add((idArtikla, kolicina));
                        }
                    }
                }

                // 3. Vraćanje artikala u skladiste
                string updateSkladiste = @"UPDATE ArtikalSkladiste SET Kolicina = CAST(CAST(Kolicina AS int) + @Kolicina AS nvarchar) WHERE IdArtikla = @IdArtikla";

                foreach (var stavka in stavke)
                {
                    using (SqlCommand cmdUpdate = new SqlCommand(updateSkladiste, conn))
                    {
                        cmdUpdate.Parameters.AddWithValue("@Kolicina", stavka.Kolicina);
                        cmdUpdate.Parameters.AddWithValue("@IdArtikla", stavka.IdArtikla);
                        int rows = cmdUpdate.ExecuteNonQuery();
                        if (rows == 0)
                            return BadRequest($"Artikal {stavka.IdArtikla} nije pronađen u skladištu.");
                    }
                }

                // 4. Postavi status dokumenta na '4'
                string updateStatus = "UPDATE Dokument SET Status = 4 WHERE BrojDokumenta = @BrojDokumenta AND Tip = 'narudzbenica'";

                using (SqlCommand cmd = new SqlCommand(updateStatus, conn))
                {
                    cmd.Parameters.AddWithValue("@BrojDokumenta", zahtev.BrojDokumenta);
                    cmd.ExecuteNonQuery();
                }

                conn.Close();
                return Ok("Dokument je uspešno opozvan i artikli su vraćeni u skladište.");
            }
        }

        [HttpGet("PosaljiDokumenteNaDabelAsync")]
        public IActionResult PosaljiDokumenteNaDabelAsync(string IdPartnera)
        {
            string webConn = _configuration.GetConnectionString("DefaultConnection");
            string dabelConn = _configuration.GetConnectionString("Dabel");

            if (string.IsNullOrEmpty(IdPartnera))
            {
                return BadRequest("IdPartnera je obavezan");
            }

            using (var conn = new SqlConnection(webConn))
            {
                conn.Open();

                string izvuciDokument = @"SELECT TOP 1 * FROM Dokument WHERE IdPartnera = @IdPartnera ORDER BY DatumDokumenta DESC";

                using (var cmd = new SqlCommand(izvuciDokument, conn))
                {
                    cmd.Parameters.AddWithValue("@IdPartnera", IdPartnera);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                            return NotFound("Nema dokumenta za datog partnera.");

                        int brojDokumenta = reader.GetInt32(reader.GetOrdinal("BrojDokumenta"));
                        string partner = reader.GetString(reader.GetOrdinal("IdPartnera"));
                        string mestoIsporuke = reader.GetString(reader.GetOrdinal("Lokacija"));
                        string komercijalistaId = reader.GetString(reader.GetOrdinal("IdKomercijaliste"));
                        string napomena = reader.GetString(reader.GetOrdinal("Napomena"));

                        reader.Close();

                        string izvuciStavke = @"SELECT * FROM StavkeDokumenta WHERE BrojDokumenta = @BrojDokumenta";

                        using (var cmdStavke = new SqlCommand(izvuciStavke, conn))
                        {
                            cmdStavke.Parameters.AddWithValue("@BrojDokumenta", brojDokumenta);

                            using (var readerStavke = cmdStavke.ExecuteReader())
                            {
                                var stavke = new List<Dictionary<string, object>>();

                                while (readerStavke.Read())
                                {
                                    var stavka = new Dictionary<string, object>();

                                    for (int i = 0; i < readerStavke.FieldCount; i++)
                                    {
                                        stavka[readerStavke.GetName(i)] = readerStavke.GetValue(i);
                                    }

                                    stavke.Add(stavka);
                                }

                                readerStavke.Close();

                                // === UPIS u drugu bazu (Dabel) ===
                                using (var dabelConnObj = new SqlConnection(dabelConn))
                                {
                                    dabelConnObj.Open();

                                    string insertDokument = @"
                                        INSERT INTO Dokument (BrojDokumenta, IdPartnera, Lokacija, IdKomercijaliste, Napomena)
                                        VALUES (@BrojDokumenta, @IdPartnera, @Lokacija, @IdKomercijaliste, @Napomena)";

                                    using (var insertDokCmd = new SqlCommand(insertDokument, dabelConnObj))
                                    {
                                        insertDokCmd.Parameters.AddWithValue("@BrojDokumenta", brojDokumenta);
                                        insertDokCmd.Parameters.AddWithValue("@IdPartnera", partner);
                                        insertDokCmd.Parameters.AddWithValue("@Lokacija", mestoIsporuke);
                                        insertDokCmd.Parameters.AddWithValue("@IdKomercijaliste", komercijalistaId);
                                        insertDokCmd.Parameters.AddWithValue("@Napomena", napomena);
                                        insertDokCmd.ExecuteNonQuery();
                                    }
                                    foreach (var s in stavke)
                                    {
                                        string insertStavka = @"
                                            INSERT INTO StavkeDokumenta (Id, IdArtikla, NazivArtikla, Cena, OriginalnaCena, Kolicina, PDV, UkupnaCena, BrojDokumenta, JM)
                                            VALUES (@Id, @IdArtikla, @NazivArtikla, @Cena, @OriginalnaCena, @Kolicina, @PDV, @UkupnaCena, @BrojDokumenta, @JM)";

                                        using (var insertStavkaCmd = new SqlCommand(insertStavka, dabelConnObj))
                                        {
                                            insertStavkaCmd.Parameters.AddWithValue("@Id", s["Id"]);
                                            insertStavkaCmd.Parameters.AddWithValue("@IdArtikla", s["IdArtikla"]);
                                            insertStavkaCmd.Parameters.AddWithValue("@NazivArtikla", s["NazivArtikla"]);
                                            insertStavkaCmd.Parameters.AddWithValue("@Cena", s["Cena"]);
                                            insertStavkaCmd.Parameters.AddWithValue("@OriginalnaCena", s["OriginalnaCena"]);
                                            insertStavkaCmd.Parameters.AddWithValue("@Kolicina", s["Kolicina"]);
                                            insertStavkaCmd.Parameters.AddWithValue("@PDV", s["PDV"]);
                                            insertStavkaCmd.Parameters.AddWithValue("@UkupnaCena", s["UkupnaCena"]);
                                            insertStavkaCmd.Parameters.AddWithValue("@BrojDokumenta", brojDokumenta);
                                            insertStavkaCmd.Parameters.AddWithValue("@JM", s["JM"]);
                                            insertStavkaCmd.ExecuteNonQuery();
                                        }
                                    }

                                    return Ok("Dokument i stavke su uspešno prebačeni u Dabel bazu.");
                                }
                            }
                        }
                    }
                }
            }
        }





    }
}
