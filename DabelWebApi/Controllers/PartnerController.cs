using DabelWebApi.Core.DTO;
using DabelWebApi.Services;
using Dapper;
using DocumentFormat.OpenXml.Office.Word;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Identity.Client;
using System.Data;
using System.Globalization;
using System.Net.Http;
using System.Text.RegularExpressions;


namespace DabelWebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PartnerController : ControllerBase
    {
        private readonly IEmailSender _emailSender;
        private readonly IConfiguration _configuration;
        private readonly HttpClient _httpClient;
        public PartnerController(IConfiguration configuration, IEmailSender emailSender, HttpClient httpClient)
        {
            _configuration = configuration;
            _emailSender = emailSender ?? throw new ArgumentNullException(nameof(emailSender));
            _httpClient = httpClient;
        }
        string OcistiAtribut(string atribut)
        {
            string bezZagrada = Regex.Replace(atribut, @"\([^\)]*\)", "").Trim();
            return bezZagrada;
        }
        [HttpGet("DajPartnere")]
        public IActionResult DajPartnere([FromQuery] string? idPartnera = null, string? idKorisnika = null)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            var partneriDict = new Dictionary<string, PartnerDTO>();

            using (SqlConnection con = new SqlConnection(konekcija))
            {
                con.Open();
                //FinKarta.Nerealizovano, FinKarta.RaspolozivoStanje, FinKarta.Kredit, FinKarta.NijeDospelo,
                string query = @"SELECT 
                    Partner.IdPartnera, Partner.Ime, Partner.Email as EmailPartnera, Partner.Adresa as AdresaPartnera, 
                    Partner.Grad as GradPartnera, Partner.Delatnost, Partner.ZIP, Partner.PIB, Partner.MaticniBroj, 
                    Partner.Telefon as TelefonPartnera, Partner.Drzava as DrzavaPartnera,  Partner.valuta,
                    FinKarta.PristigloNaNaplatu, FinKarta.RaspolozivoStanje, FinKarta.DozvoljenoZaduzenje, FinKarta.TrenutnoZaduzenje,
                    PartnerDostave.Drzava as DrzavaDostave, PartnerDostave.Grad as GradDostave, PartnerDostave.Adresa as AdresaDostave, 
                    PartnerDostave.PostBroj, PartnerDostave.opstina, PartnerDostave.KontaktOsoba, 
                    PartnerDostave.Telefon as TelefonDostave, PartnerDostave.Email as EmailDostave, PartnerDostave.sifra as SifraDostave, 
                    Rabat.Rabat,
                    Komercijalisti.IdProdavca, Komercijalisti.Naziv, 
                    Komercijalisti.Email as EmailKomercijaliste, Komercijalisti.Telefon as TelefonKomercijaliste,
                    Valute.valuta as ValutaNovca,
                    Drzava.stopaPoreza, LoginPodaci.Lokacija
                    FROM Partner 
                    LEFT JOIN FinKarta ON Partner.IdPartnera = FinKarta.IdPartnera
                    LEFT JOIN PartnerDostave ON Partner.IdPartnera = PartnerDostave.IdPartnera
                    LEFT JOIN Rabat ON Partner.IdPartnera = Rabat.IdPartnera
                    LEFT JOIN Komercijalisti ON Partner.idKomercijaliste = Komercijalisti.idProdavca
                    LEFT JOIN LoginPodaci on LoginPodaci.Partner = Partner.IdPartnera
                    LEFT JOIN Valute On Partner.Drzava = Valute.zemlja 
                    LEFT JOIN Drzava on Partner.Drzava = Drzava.Naziv
                    
                ";
                if (!string.IsNullOrEmpty(idPartnera) || !string.IsNullOrEmpty(idKorisnika))
                {
                    query += " WHERE LoginPodaci.Partner = @idPartnera AND LoginPodaci.IdKorisnika = @idKorisnika";
                }

                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    if (!string.IsNullOrEmpty(idPartnera))
                    {
                        cmd.Parameters.AddWithValue("@idPartnera", idPartnera);
                        cmd.Parameters.AddWithValue("@idKorisnika", idKorisnika);
                    }

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string partnerId = reader["IdPartnera"] != DBNull.Value ? reader["IdPartnera"].ToString() : "0";
                            if (!partneriDict.ContainsKey(partnerId))
                            {
                                var partner = new PartnerDTO();
                                partner.IdPartnera = partnerId;
                                partner.Ime = reader["Ime"] != DBNull.Value ? reader["Ime"].ToString() : "0";
                                partner.Email = reader["EmailPartnera"] != DBNull.Value ? reader["EmailPartnera"].ToString() : "0";
                                partner.Adresa = reader["AdresaPartnera"] != DBNull.Value ? reader["AdresaPartnera"].ToString() : "0";
                                partner.Grad = reader["GradPartnera"] != DBNull.Value ? reader["GradPartnera"].ToString() : "0";
                                partner.Delatnost = reader["Delatnost"] != DBNull.Value ? reader["Delatnost"].ToString() : "0";
                                partner.Drzava = reader["DrzavaPartnera"] != DBNull.Value ? reader["DrzavaPartnera"].ToString() : "0";
                                partner.ZIP = reader["ZIP"] != DBNull.Value ? reader["ZIP"].ToString() : "0";
                                partner.PIB = reader["PIB"] != DBNull.Value ? reader["PIB"].ToString() : "0";
                                partner.MaticniBroj = reader["MaticniBroj"] != DBNull.Value ? reader["MaticniBroj"].ToString() : "0";
                                partner.Telefon = reader["TelefonPartnera"] != DBNull.Value ? reader["TelefonPartnera"].ToString() : "0";
                                partner.Valuta = reader["valuta"] != DBNull.Value ? Convert.ToDouble(reader["valuta"]) : 0;
                                partner.stopaPoreza = reader["stopaPoreza"] != DBNull.Value ? Convert.ToDouble(reader["stopaPoreza"]) : 0;
                                partner.Lokacija = reader["Lokacija"] != DBNull.Value ? reader["Lokacija"].ToString() : "";
                                partner.FinKarta = new FinKartaDTO();
                                partner.FinKarta.idPartnera = partnerId;
                                partner.FinKarta.PristigloNaNaplatu = reader["PristigloNaNaplatu"] != DBNull.Value ? Convert.ToDouble(reader["PristigloNaNaplatu"]) : 0;
                                partner.FinKarta.RaspolozivoStanje = reader["RaspolozivoStanje"] != DBNull.Value ? Convert.ToDouble(reader["RaspolozivoStanje"]) : 0;
                                partner.FinKarta.DozvoljenoZaduzenje = reader["DozvoljenoZaduzenje"] != DBNull.Value ? Convert.ToDouble(reader["DozvoljenoZaduzenje"]) : 0;
                                partner.FinKarta.TrenutnoZaduzenje = reader["TrenutnoZaduzenje"] != DBNull.Value ? Convert.ToDouble(reader["TrenutnoZaduzenje"]) : 0;
                                partner.PartnerRabat = new PartnerRabatDTO();
                                partner.PartnerRabat.IdPartnera = partnerId;
                                partner.PartnerRabat.Rabat = reader["Rabat"] != DBNull.Value ? Convert.ToDouble(reader["Rabat"]) : 0;
                                partner.Komercijalisti = new KomercijalistaDTO();
                                partner.Komercijalisti.id = reader["IdProdavca"] != DBNull.Value ? reader["IdProdavca"].ToString() : "0";
                                partner.Komercijalisti.naziv = reader["Naziv"] != DBNull.Value ? reader["Naziv"].ToString() : "0";
                                partner.Komercijalisti.email = reader["EmailKomercijaliste"] != DBNull.Value ? reader["EmailKomercijaliste"].ToString() : "0";
                                partner.Komercijalisti.telefon = reader["TelefonKomercijaliste"] != DBNull.Value ? reader["TelefonKomercijaliste"].ToString() : "0";
                                partner.PartnerDostava = new List<PartnerDostaveDTO>();
                                partner.ValutaNovca = reader.GetString(reader.GetOrdinal("ValutaNovca"));
                                partneriDict.Add(partnerId, partner);
                            }

                            if (reader["DrzavaDostave"] != DBNull.Value || reader["GradDostave"] != DBNull.Value || reader["AdresaDostave"] != DBNull.Value)
                            {
                                var dostava = new PartnerDostaveDTO
                                {
                                    Drzava = reader["DrzavaDostave"] != DBNull.Value ? reader["DrzavaDostave"].ToString() : "0",
                                    Grad = reader["GradDostave"] != DBNull.Value ? reader["GradDostave"].ToString() : "0",
                                    Adresa = reader["AdresaDostave"] != DBNull.Value ? reader["AdresaDostave"].ToString() : "0",
                                    PostBroj = reader["PostBroj"] != DBNull.Value ? reader["PostBroj"].ToString() : "0",
                                    opstina = reader["opstina"] != DBNull.Value ? reader["opstina"].ToString() : "0",
                                    KontaktOsoba = reader["KontaktOsoba"] != DBNull.Value ? reader["KontaktOsoba"].ToString() : "0",
                                    Telefon = reader["TelefonDostave"] != DBNull.Value ? reader["TelefonDostave"].ToString() : "0",
                                    Email = reader["EmailDostave"] != DBNull.Value ? reader["EmailDostave"].ToString() : "0",
                                    sifra = reader["SifraDostave"] != DBNull.Value ? reader["SifraDostave"].ToString() : "0"
                                };

                                var existingDostava = partneriDict[partnerId].PartnerDostava
                                    .FirstOrDefault(d => d.Drzava == dostava.Drzava && d.Grad == dostava.Grad && d.Adresa == dostava.Adresa);

                                if (existingDostava == null)
                                {
                                    partneriDict[partnerId].PartnerDostava.Add(dostava);
                                }
                            }

                        }
                    }
                }
            }
            return Ok(partneriDict.Values.ToList());
        }

        [HttpGet("DajUplatePartnera")]
        public IActionResult DajUplatePartnera([FromQuery] string idPartnera)
        {
            if (string.IsNullOrEmpty(idPartnera))
            {
                return BadRequest("idPartnera je obavezan u upitu.");
            }

            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection con = new SqlConnection(konekcija))
            {
                con.Open();
                string query = @"SELECT id, partner, potrazuje, datumPristizanja FROM PartnerUplate where partner = @partner AND potrazuje <> 0";
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@partner", idPartnera);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        var uplate = new List<PartnerUplataDTO>();
                        while (reader.Read())
                        {
                            uplate.Add(new PartnerUplataDTO
                            {
                                id = reader.GetInt32(reader.GetOrdinal("id")),
                                partner = reader.GetString(reader.GetOrdinal("partner")),
                                potrazuje = reader.GetDecimal(reader.GetOrdinal("potrazuje")),
                                datumPristizanja = reader.GetDateTime(reader.GetOrdinal("datumPristizanja"))
                            });
                        }
                        return Ok(uplate);
                    }
                }
            }
        }

      

        [HttpGet("POA")]
        public IActionResult POA([FromQuery] string idPartnera, [FromQuery] string idKorisnika)
        {
            if (string.IsNullOrWhiteSpace(idKorisnika) || string.IsNullOrWhiteSpace(idPartnera))
            {
                return BadRequest("idKorisnika i idPartnera su obavezni u upitu.");
            }

            Dictionary<string, string> atributMapiranje = new Dictionary<string, string>
            {
                { "Zavr.obr-boja", "Boja" },
                { "Model", "Model" },
                { "Robna marka", "Robna marka" },
                { "Materijal", "Materijal" },
                { "Pakovanje", "Pakovanje" },
                { "Upotreba", "Upotreba" }
            };

            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (var conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string query = @"
                    SELECT Artikal.*, POA.Status, ArtikalCena.Cena, LoginPodaci.Partner, ArtikalSkladiste.Kolicina,
                           Akcije.Cena as AkcijskaCena, Akcije.DatumOd, Akcije.DatumDo, Akcije.Kolicina as AkcijskaKolicina,
                           ArtikalAtribut.ImeAtributa, ArtikalAtribut.Vrednost,
                           PoslednjaKupovina.DatumPoslednjeKupovine, PoslednjaKupovina.KupljenaKolicina, ArtikalPristizanje.Kolicina as KolicinaPristizanja, ArtikalPristizanje.Datum as DatumPristizanja
                    FROM POA
                    LEFT JOIN Artikal ON POA.IdArtikla = Artikal.IdArtikla
                    LEFT JOIN ArtikalCena ON POA.IdArtikla = ArtikalCena.IdArtikla
                    LEFT JOIN LoginPodaci ON POA.IdPartnera = LoginPodaci.IdKorisnika
                    LEFT JOIN ArtikalSkladiste ON POA.IdArtikla = ArtikalSkladiste.IdArtikla
                    OUTER APPLY (
                        SELECT TOP 1 DatumPoslednjeKupovine, Kolicina as KupljenaKolicina
                        FROM IstorijaKupovine
                        WHERE IstorijaKupovine.IdArtikla = POA.IdArtikla
                        ORDER BY DatumPoslednjeKupovine DESC
                    ) AS PoslednjaKupovina
                    LEFT JOIN Akcije ON LoginPodaci.Partner = Akcije.partner
                    LEFT JOIN ArtikalPristizanje on POA.IdArtikla = ArtikalPristizanje.Artikal
                    LEFT JOIN ArtikalAtribut ON POA.IdArtikla = ArtikalAtribut.IdArtikla
                        AND ArtikalAtribut.ImeAtributa IN ('Pakovanje(10)', 'Upotreba(9)', 'Zavr.obr-boja(6)', 'Robna marka(7)', 'Materijal(5)', 'Model(4)')
                    WHERE POA.IdPartnera = @idKorisnika
                    AND POA.Status = '1'";


                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@idPartnera", idPartnera);
                    cmd.Parameters.AddWithValue("@idKorisnika", idKorisnika);

                    var artikli = new List<ArtikalDTO>();
                    int totalCount = 0;

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var existingArtikal = artikli.FirstOrDefault(a => a.IdArtikla == reader.GetString(reader.GetOrdinal("IdArtikla")));

                            if (existingArtikal == null)
                            {
                                var artikal = new ArtikalDTO
                                {
                                    IdArtikla = reader.GetString(reader.GetOrdinal("IdArtikla")),
                                    Naziv = reader.GetString(reader.GetOrdinal("Naziv")),
                                    Barkod = reader.GetString(reader.GetOrdinal("Barkod")),
                                    JM = reader.GetString(reader.GetOrdinal("Jm")),
                                    KategorijaId = reader.GetString(reader.GetOrdinal("KategorijaId")),
                                    KolZaIzdavanje = reader.GetInt32(reader.GetOrdinal("KolZaIzdavanje")),
                                    Kolicina = reader.GetString(reader.GetOrdinal("Kolicina")),
                                    ArtikalCene = new List<CeneDTO>(),
                                    ArtikalAtributi = new List<ArtikalAtributDTO>(),
                                    ArtikalIstorija = new List<ArtikalIstorijaDTO>(),
                                    DatumPristizanja = new List<DatumPristizanjaArtiklaDTO>()
                                };

                                if (!reader.IsDBNull(reader.GetOrdinal("cena")))
                                {
                                    artikal.ArtikalCene.Add(new CeneDTO
                                    {
                                        Cena = reader.GetDouble(reader.GetOrdinal("cena")),
                                        Akcija = new AkcijeDTO
                                        {
                                            IdArtikla = artikal.IdArtikla,
                                            Cena = reader["AkcijskaCena"] != DBNull.Value ? Convert.ToDouble(reader.GetOrdinal("AkcijskaCena")) : 0,
                                            DatumOd = reader["DatumOd"] != DBNull.Value ? Convert.ToDateTime(reader["DatumOd"]) : DateTime.MinValue,
                                            DatumDo = reader["DatumDo"] != DBNull.Value ? Convert.ToDateTime(reader["DatumDo"]) : DateTime.MinValue,
                                            Kolicina = reader["AkcijskaKolicina"] != DBNull.Value ? Convert.ToInt32(reader["AkcijskaKolicina"]) : 0
                                        }
                                    });
                                }
                                ;

                                if (!reader.IsDBNull(reader.GetOrdinal("DatumPoslednjeKupovine")))
                                {
                                    artikal.ArtikalIstorija.Add(new ArtikalIstorijaDTO
                                    {
                                        idArtikla = artikal.IdArtikla,
                                        DatumPoslednjeKupovine = reader.GetDateTime(reader.GetOrdinal("DatumPoslednjeKupovine")),
                                        Kolicina = reader.GetInt32(reader.GetOrdinal("KupljenaKolicina"))
                                    });
                                }
                                ;

                                if (!reader.IsDBNull(reader.GetOrdinal("DatumPristizanja")))
                                {
                                    artikal.DatumPristizanja.Add(new DatumPristizanjaArtiklaDTO
                                    {
                                        Kolicina = reader.GetString(reader.GetOrdinal("KolicinaPristizanja")),
                                        Datum = reader.GetDateTime(reader.GetOrdinal("DatumPristizanja"))
                                    });
                                }

                                // Dodaj atribute ako još nisu dodati
                                if (reader["ImeAtributa"] != DBNull.Value)
                                {
                                    var imeAtributa = OcistiAtribut(reader["ImeAtributa"].ToString());
                                    if (atributMapiranje.ContainsKey(imeAtributa))
                                    {
                                        imeAtributa = atributMapiranje[imeAtributa];
                                    }

                                    // Proveravamo da li je atribut već dodan
                                    if (!artikal.ArtikalAtributi.Any(a => a.ImeAtributa == imeAtributa && a.Vrednost == reader["Vrednost"].ToString()))
                                    {
                                        artikal.ArtikalAtributi.Add(new ArtikalAtributDTO
                                        {
                                            ImeAtributa = imeAtributa,
                                            Vrednost = reader["Vrednost"].ToString()
                                        });
                                    }
                                }

                                artikli.Add(artikal);
                                totalCount++;
                            }
                            else
                            {
                                if (!reader.IsDBNull(reader.GetOrdinal("ImeAtributa")))
                                {
                                    var imeAtributa = OcistiAtribut(reader["ImeAtributa"].ToString());
                                    if (atributMapiranje.ContainsKey(imeAtributa))
                                    {
                                        imeAtributa = atributMapiranje[imeAtributa];
                                    }

                                    if (!existingArtikal.ArtikalAtributi.Any(a => a.ImeAtributa == imeAtributa && a.Vrednost == reader["Vrednost"].ToString()))
                                    {
                                        var atribut = new ArtikalAtributDTO
                                        {
                                            IdArtikla = existingArtikal.IdArtikla,
                                            ImeAtributa = imeAtributa,
                                            Vrednost = reader["Vrednost"].ToString()
                                        };

                                        existingArtikal.ArtikalAtributi.Add(atribut);
                                    }
                                }

                                if (!existingArtikal.ArtikalCene.Any(c => c.Cena == reader.GetDouble(reader.GetOrdinal("Cena"))))
                                {
                                    existingArtikal.ArtikalCene.Add(new CeneDTO
                                    {
                                        Cena = reader.GetDouble(reader.GetOrdinal("Cena")),
                                        Akcija = new AkcijeDTO
                                        {
                                            IdArtikla = existingArtikal.IdArtikla,
                                            Cena = reader["AkcijskaCena"] != DBNull.Value ? Convert.ToDouble(reader.GetOrdinal("AkcijskaCena")) : 0,
                                            DatumOd = reader["DatumOd"] != DBNull.Value ? Convert.ToDateTime(reader["DatumOd"]) : DateTime.MinValue,
                                            DatumDo = reader["DatumDo"] != DBNull.Value ? Convert.ToDateTime(reader["DatumDo"]) : DateTime.MinValue,
                                            Kolicina = reader["AkcijaKolicina"] != DBNull.Value ? Convert.ToInt32(reader["AkcijaKolicina"]) : 0
                                        }
                                    });
                                }
                            }
                        }
                        return Ok(new { Artikli = artikli, totalCount = totalCount });
                    }
                }
            }
        }

        [HttpPost("OmiljeniArtikal/Toggle")]
        public IActionResult ToggleOmiljeniArtikal([FromBody] POA request)
        {
            // zameniti da je partner zapravo korisnik
            if (string.IsNullOrEmpty(request.IdKorisnika) || string.IsNullOrEmpty(request.IdArtikla))
            {
                return BadRequest("IdKorisnika i IdArtikla su obavezni.");
            }

            if (request.Status != 0 && request.Status != 1)
            {
                return BadRequest("Status mora biti 0 ili 1.");
            }

            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection con = new SqlConnection(konekcija))
            {
                con.Open();

                string query = "SELECT COUNT(1) FROM POA WHERE IdPartnera = @idKorisnika AND IdArtikla = @idArtikla";
                using (SqlCommand cmd = new SqlCommand(query, con))
                {
                    cmd.Parameters.AddWithValue("@idKorisnika", request.IdKorisnika);
                    cmd.Parameters.AddWithValue("@idArtikla", request.IdArtikla);

                    int postoji = (int)cmd.ExecuteScalar();

                    if (postoji == 0)
                    {
                        string insert = "INSERT INTO POA (IdPartnera, IdArtikla, Status) VALUES (@idKorisnika, @idArtikla, @status)";
                        using (SqlCommand insertCmd = new SqlCommand(insert, con))
                        {
                            insertCmd.Parameters.AddWithValue("@idKorisnika", request.IdKorisnika);
                            insertCmd.Parameters.AddWithValue("@idArtikla", request.IdArtikla);
                            insertCmd.Parameters.AddWithValue("@status", request.Status);
                            insertCmd.ExecuteNonQuery();
                        }
                        return Ok("Zapis dodat.");
                    }
                    else
                    {
                        string update = "UPDATE POA SET Status = @status WHERE IdPartnera = @idKorisnika AND IdArtikla = @idArtikla";
                        using (SqlCommand updateCmd = new SqlCommand(update, con))
                        {
                            updateCmd.Parameters.AddWithValue("@idKorisnika", request.IdKorisnika);
                            updateCmd.Parameters.AddWithValue("@idArtikla", request.IdArtikla);
                            updateCmd.Parameters.AddWithValue("@status", request.Status);
                            updateCmd.ExecuteNonQuery();
                        }
                        return Ok("Zapis ažuriran.");
                    }
                }
            }
        }

        [HttpPut("PromenaLozinke")]
        public IActionResult PromenaLozinke([FromBody] PromenaLozinkeDTO dto)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            if (string.IsNullOrEmpty(dto.IdPartnera) || string.IsNullOrEmpty(dto.Lozinka) || string.IsNullOrEmpty(dto.NovaLozinka) || string.IsNullOrEmpty(dto.PotvrdaLozinke))
                return BadRequest("Sva polja su obavezna");

            if (dto.NovaLozinka != dto.PotvrdaLozinke)
                return BadRequest("Nove lozinke se ne poklapaju");

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string trenutnaLozinka = "SELECT Lozinka FROM LoginPodaci Where IdKorisnika = @IdPartnera";
                string trenutnaLozinkaIzBaze = null;

                using (SqlCommand cmd = new SqlCommand(trenutnaLozinka, conn))
                {
                    cmd.Parameters.AddWithValue("@IdPartnera", dto.IdPartnera);
                    var rezultat = cmd.ExecuteScalar();

                    if (rezultat == null)
                        return NotFound("Partner nije pronadjen");

                    trenutnaLozinkaIzBaze = rezultat.ToString();

                    if (trenutnaLozinkaIzBaze != dto.Lozinka)
                        return BadRequest("Pogresna lozinka");

                    string updateLozinka = "UPDATE LoginPodaci SET Lozinka = @novaLozinka WHERE IdKorisnika = @IdPartnera";

                    using (SqlCommand updateCmd = new SqlCommand(updateLozinka, conn))
                    {
                        updateCmd.Parameters.AddWithValue("@novaLozinka", dto.NovaLozinka);
                        updateCmd.Parameters.AddWithValue("@IdPartnera", dto.IdPartnera);
                        updateCmd.ExecuteNonQuery();
                    }
                    return Ok("Lozinka je uspesno promenjena");
                }
            }
        }


        [HttpPost("PosaljiLinkZaAktivaciju")]
        public async Task<IActionResult> PosaljiLinkZaAktivaciju([FromBody] EmailZaAktivacijuDTO dto)
        {

            if (string.IsNullOrEmpty(dto.Email) || string.IsNullOrEmpty(dto.MB))
            {
                Console.WriteLine("❌ Email ili Matični broj nije prosleđen");
                return BadRequest(new { poruka = "Email i matični broj su obavezni" });
            }


            using var conn = new SqlConnection(_configuration.GetConnectionString("DefaultConnection"));
            await conn.OpenAsync();

            string idPartnera;
            var cmd = new SqlCommand("SELECT idPartnera FROM Partner WHERE MaticniBroj = @MB", conn);
            cmd.Parameters.AddWithValue("@MB", dto.MB);

            var result = await cmd.ExecuteScalarAsync();

            if (result == null)
            {
                Console.WriteLine($"❌ Partner sa MB {dto.MB} nije pronađen u bazi");
                return NotFound(new { poruka = "Partner sa tim Matičnim brojem nije pronađen u bazi podataka." });
            }

            idPartnera = (string)result;

            var proveriNalogCmd = new SqlCommand("SELECT isVerifikovan FROM LoginPodaci WHERE KorisnickoIme = @Email", conn);
            proveriNalogCmd.Parameters.AddWithValue("@Email", dto.Email);
            var isVerifikovanObj = await proveriNalogCmd.ExecuteScalarAsync();

            if (isVerifikovanObj != null)
            {
                int isVerifikovan = Convert.ToInt32(isVerifikovanObj);

                if (isVerifikovan == 1)
                {
                    Console.WriteLine("❌ Nalog je već aktiviran.");
                    return BadRequest(new { poruka = "Nalog je već aktiviran." });
                }
                // else ostaje prazan radi continue;
            }
            else
            {
                var insertLoginCmd = new SqlCommand(@"INSERT INTO LoginPodaci (IdKorisnika, KorisnickoIme, Lozinka, IsVerifikovan, Partner) VALUES 
                        (@IdKorisnika, @Email, @Lozinka, 0, @Partner)", conn); // 0 se piše dok se korisnik ne verifikuje putem email adrese

                insertLoginCmd.Parameters.AddWithValue("@IdKorisnika", idPartnera);
                insertLoginCmd.Parameters.AddWithValue("@Email", dto.Email);
                insertLoginCmd.Parameters.AddWithValue("@Lozinka", "null");
                insertLoginCmd.Parameters.AddWithValue("@Partner", idPartnera);

                await insertLoginCmd.ExecuteNonQueryAsync();
            }

            // Generisanje tokena verifikacije ( u trajanju od 24h )
            var token = Guid.NewGuid().ToString();

            var insertTokenCmd = new SqlCommand(@"INSERT INTO WEBVerifikacija (Token, IdPartnera, DatumIsteka)
                    VALUES (@Token, @IdPartnera, @DatumIsteka)", conn);

            insertTokenCmd.Parameters.AddWithValue("@Token", token);
            insertTokenCmd.Parameters.AddWithValue("@IdPartnera", idPartnera);
            insertTokenCmd.Parameters.AddWithValue("@DatumIsteka", DateTime.UtcNow.AddHours(24));

            await insertTokenCmd.ExecuteNonQueryAsync();
            string ip = await _httpClient.GetStringAsync("https://api.ipify.org");

            // Slanje email-a za verifikaciju
            string link = $"http://{ip}:3001/aktivacija?token={token}"; // url sajta do postavljanja lozinke
            //string link = $"http://localhost:3000" + $"/aktivacija?token={token}"; // url sajta do postavljanja lozinke

            string body = $@"
                <p>Poštovani,</p>
                <p>Da biste aktivirali svoj WEB nalog i postavili lozinku, kliknite na sledeći link:</p>
                <p><a href='{link}' style='background-color: #007bff; color: white; padding: 10px 15px; text-decoration: none; border-radius: 5px;'>Aktiviraj nalog</a></p>
                <p>Link za aktivaciju važi 24 sata.</p>
                <br/>
                <p>S poštovanjem,<br/>Dabel.rs</p>";

            await _emailSender.SendEmailAsync(dto.Email, "Aktivacija naloga", body);

            return Ok(new { poruka = "Link za aktivaciju je poslat na vašu email adresu." });
        }

        [HttpPost("PostaviLozinku")]
        public async Task<IActionResult> PostaviLozinku([FromBody] PostaviLozinkuDTO dto)
        {
            try
            {
                if (dto == null)
                {
                    return BadRequest(new { poruka = "Podaci nisu poslati." });
                }

                //if (string.IsNullOrEmpty(dto.Token) || string.IsNullOrEmpty(dto.Lozinka))
                //{
                //    return BadRequest(new { poruka = "Token i lozinka su obavezni." });
                //}

                string konekcija = _configuration.GetConnectionString("DefaultConnection");

                using (SqlConnection conn = new SqlConnection(konekcija))
                {
                    await conn.OpenAsync();

                    string query = "SELECT IdPartnera, DatumIsteka FROM WEBVerifikacija WHERE Token = @Token";
                    using var cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@Token", dto.Token);

                    using var reader = await cmd.ExecuteReaderAsync();

                    if (!reader.HasRows)
                    {
                        return BadRequest(new { poruka = "Nevažeći token." });
                    }

                    await reader.ReadAsync();
                    string idPartnera = reader.GetString(0);
                    DateTime datumIsteka = reader.GetDateTime(1);
                    reader.Close();

                    string dajKorisnickoIme = @"SELECT KorisnickoIme FROM LoginPodaci WHERE IdKorisnika = @IdKorisnika";
                    using var korisnickoImeCMD = new SqlCommand(dajKorisnickoIme, conn);
                    korisnickoImeCMD.Parameters.AddWithValue("@IdKorisnika", idPartnera);
                    using var korisnickoImeReader = await korisnickoImeCMD.ExecuteReaderAsync();

                    await korisnickoImeReader.ReadAsync();
                    string korisnickoIme = korisnickoImeReader.GetString(0);
                    korisnickoImeReader.Close();


                    if (datumIsteka < DateTime.UtcNow)
                    {
                        return BadRequest(new { poruka = "Token je istekao." });
                    }

                    string proveriLoginQuery = "SELECT COUNT(*) FROM LoginPodaci WHERE IdKorisnika = @IdKorisnika";
                    using var proveriCmd = new SqlCommand(proveriLoginQuery, conn);
                    proveriCmd.Parameters.AddWithValue("@IdKorisnika", idPartnera);
                    int count = (int)await proveriCmd.ExecuteScalarAsync();

                    if (count == 0)
                    {
                        string emailQuery = "SELECT Email FROM Partner WHERE idPartnera = @IdPartnera";
                        using var emailCmd = new SqlCommand(emailQuery, conn);
                        emailCmd.Parameters.AddWithValue("@IdPartnera", idPartnera);
                        var emailObj = await emailCmd.ExecuteScalarAsync();
                        string email = emailObj != null ? emailObj.ToString() : null;

                        if (string.IsNullOrEmpty(email))
                        {
                            return BadRequest(new { poruka = "Email nije pronađen za korisnika." });
                        }

                        string insertLoginQuery = @"INSERT INTO LoginPodaci (IdKorisnika, Lozinka, Partner) VALUES 
                            (@IdKorisnika, @Lozinka, @Partner)";
                        using var insertCmd = new SqlCommand(insertLoginQuery, conn);
                        insertCmd.Parameters.AddWithValue("@IdKorisnika", idPartnera);
                        insertCmd.Parameters.AddWithValue("@Lozinka", dto.Lozinka);
                        insertCmd.Parameters.AddWithValue("@Partner", idPartnera);
                        await insertCmd.ExecuteNonQueryAsync();
                    }
                    else
                    {
                        // Radimo update lozinke jer je ostala 'null' na kreiranju, i stavljamo verifikaciju na '1'
                        string updateLozinkaQuery = "UPDATE LoginPodaci SET Lozinka = @Lozinka, IsVerifikovan = 1 WHERE IdKorisnika = @IdKorisnika AND KorisnickoIme = @korisnickoIme";
                        using var updateCmd = new SqlCommand(updateLozinkaQuery, conn);
                        updateCmd.Parameters.AddWithValue("@Lozinka", dto.Lozinka);
                        updateCmd.Parameters.AddWithValue("@IdKorisnika", idPartnera);
                        updateCmd.Parameters.AddWithValue("@korisnickoIme", korisnickoIme);
                        await updateCmd.ExecuteNonQueryAsync();
                    }

                    string deleteTokenQuery = "DELETE FROM WEBVerifikacija WHERE Token = @Token";
                    using var deleteCmd = new SqlCommand(deleteTokenQuery, conn);
                    deleteCmd.Parameters.AddWithValue("@Token", dto.Token);
                    await deleteCmd.ExecuteNonQueryAsync();

                    string checkUlogaQuery = @"SELECT COUNT(*) FROM UlogeKorisnici WHERE idKorisnika = @IdKorisnika";
                    using var checkUlogaCmd = new SqlCommand(checkUlogaQuery, conn);
                    checkUlogaCmd.Parameters.AddWithValue("@IdKorisnika", idPartnera);
                    int ulogaCount = (int)await checkUlogaCmd.ExecuteScalarAsync();

                    if (ulogaCount > 0)
                    {
                        // samo continue;
                    }
                    else
                    {
                        string insertUlogaQuery = @"INSERT INTO UlogeKorisnici (idKorisnika, idUloge) VALUES (@IdKorisnika, (SELECT id FROM WEBUloge WHERE uloga = 'PARTNER'))";
                        using var insertUlogaCmd = new SqlCommand(insertUlogaQuery, conn);
                        insertUlogaCmd.Parameters.AddWithValue("@IdKorisnika", idPartnera);
                        await insertUlogaCmd.ExecuteNonQueryAsync();
                    }
                    return Ok(new { poruka = "Lozinka uspešno postavljena." });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { poruka = "Greška prilikom postavljanja lozinke.", detalji = ex.ToString() });
            }
        }

        // Služi za slanje poruka preko kontakt forme
        [HttpPost("PosaljiPoruku")]
        public async Task<IActionResult> PosaljiPoruku([FromBody] KontaktPorukaDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Ime) ||
                string.IsNullOrWhiteSpace(dto.Email) ||
                string.IsNullOrWhiteSpace(dto.Naslov) ||
                string.IsNullOrWhiteSpace(dto.Poruka))
            {
                return BadRequest(new { poruka = "Sva obavezna polja moraju biti popunjena." });
            }

            var body = $@"
                <p><strong>Ime i prezime:</strong> {dto.Ime}</p>
                <p><strong>Kompanija:</strong> {dto.Kompanija}</p>
                <p><strong>Email:</strong> {dto.Email}</p>
                <p><strong>Naslov:</strong> {dto.Naslov}</p>
                <p><strong>Poruka:</strong><br />{dto.Poruka}</p>";

            await _emailSender.SendEmailAsync("dusan.strbac01@gmail.com", $"Dabel kontakt: {dto.Naslov}", body);

            return Ok(new { poruka = "Vaša poruka je uspešno poslata." });
        }

        // PodKorisnik partnerov
        private async Task<string> GenerisiIdKorisnikaAsync(SqlConnection conn)
        {
            string upit = @"SELECT TOP 1 IdKorisnika FROM PartnerKorisnici ORDER BY IdKorisnika DESC";

            using (var cmd = new SqlCommand(upit, conn))
            {
                var poslednjiId = await cmd.ExecuteScalarAsync();

                // Prvi korisnik uvek krece sa ID ispod u return-u oznacen
                if (poslednjiId == DBNull.Value || poslednjiId == null)
                {
                    return "K100";
                }

                // Ako postoji poslednji ID, uzimamo broj bez "K" i dodajem +1 i vracamo u return K
                string brojIda = poslednjiId.ToString().Substring(1);
                int broj = int.Parse(brojIda);
                broj++;

                return "K" + broj.ToString();
            }
        }

        [HttpPost("KreirajKorisnika")]
        public async Task<IActionResult> KreirajKorisnika([FromBody] KreirajKorisnikaDTO kreirajKorisnika)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                await conn.OpenAsync();

                string proveraPostojanja = @"SELECT COUNT(*) FROM PartnerKorisnici WHERE Email = @Email OR KorisnickoIme = @KorisnickoIme";

                using (var checkCmd = new SqlCommand(proveraPostojanja, conn))
                {
                    checkCmd.Parameters.AddWithValue("@Email", kreirajKorisnika.Email);
                    checkCmd.Parameters.AddWithValue("@KorisnickoIme", kreirajKorisnika.KorisnickoIme);

                    int korisnikPostoji = (int)await checkCmd.ExecuteScalarAsync();

                    if (korisnikPostoji > 0)
                    {
                        return Conflict(new { message = "Korisničko ime ili email već postoje u sistemu" });
                    }
                }

                string idKorisnika = await GenerisiIdKorisnikaAsync(conn);

                string proveraId = @"SELECT COUNT(*) FROM PartnerKorisnici WHERE IdKorisnika = @IdKorisnika";
                using (var checkIdCmd = new SqlCommand(proveraId, conn))
                {
                    checkIdCmd.Parameters.AddWithValue("@IdKorisnika", idKorisnika);
                    int idPostoji = (int)await checkIdCmd.ExecuteScalarAsync();

                    if (idPostoji > 0)
                    {
                        idKorisnika = await GenerisiIdKorisnikaAsync(conn);
                    }
                }

                try
                {
                    string insertQuery = @"INSERT INTO PartnerKorisnici (IdKorisnika, Email, Telefon, Partner, KorisnickoIme) 
                                   VALUES (@IdKorisnika, @Email, @Telefon, @Partner, @KorisnickoIme)";

                    using (var cmd = new SqlCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@IdKorisnika", idKorisnika);
                        cmd.Parameters.AddWithValue("@Email", kreirajKorisnika.Email);
                        //cmd.Parameters.AddWithValue("@Lozinka", kreirajKorisnika.Lozinka);
                        cmd.Parameters.AddWithValue("@Telefon", kreirajKorisnika.Telefon);
                        cmd.Parameters.AddWithValue("@Partner", kreirajKorisnika.Partner);
                        cmd.Parameters.AddWithValue("@KorisnickoIme", kreirajKorisnika.KorisnickoIme);

                        await cmd.ExecuteNonQueryAsync();
                    }

                    // Upisivanje u loginPodatke

                    string upisiLoginPodatke = @"INSERT INTO LoginPodaci (IdKorisnika, KorisnickoIme, Lozinka, isVerifikovan, Partner,Lokacija) 
                                           VALUES (@IdKorisnika, @KorisnickoIme, @Lozinka, 0, @Partner, @Lokacija)"; // isVerifikovan 0 jer podkorisnik mora da verifikuje nalog

                    using (var loginCmd = new SqlCommand(upisiLoginPodatke, conn))
                    {
                        loginCmd.Parameters.AddWithValue("@IdKorisnika", idKorisnika);
                        loginCmd.Parameters.AddWithValue("@KorisnickoIme", kreirajKorisnika.KorisnickoIme);
                        loginCmd.Parameters.AddWithValue("@Lozinka", "null"); // lozinka se postavlja nakon verifikacije putem email-a
                        loginCmd.Parameters.AddWithValue("@Partner", kreirajKorisnika.Partner);
                        loginCmd.Parameters.AddWithValue("@Lokacija", kreirajKorisnika.Lokacija);
                        await loginCmd.ExecuteNonQueryAsync();
                    }

                    // Slanje email-a podkorisniku za postavljanje lozinke i aktivaciju naloga

                    var token = Guid.NewGuid().ToString();

                    var insertTokenCmd = new SqlCommand(@"INSERT INTO WEBVerifikacija (Token, IdPartnera, DatumIsteka)
                            VALUES (@Token, @IdPartnera, @DatumIsteka)", conn);

                    insertTokenCmd.Parameters.AddWithValue("@Token", token);
                    insertTokenCmd.Parameters.AddWithValue("@IdPartnera", idKorisnika);
                    insertTokenCmd.Parameters.AddWithValue("@DatumIsteka", DateTime.UtcNow.AddHours(24));
                    await insertTokenCmd.ExecuteNonQueryAsync();

                    string ip = await _httpClient.GetStringAsync("https://api.ipify.org");
                    string link = $"http://{ip}:3001/aktivacija?token={token}"; // url sajta do postavljanja lozinke
                    //string link = $"http://localhost:3000" + $"/aktivacija?token={token}"; // url sajta do postavljanja lozinke

                    string body = $@"
                                    <p>Poštovani {kreirajKorisnika.KorisnickoIme},</p>
                                    <p>Vaš nalog je uspešno kreiran. Da biste postavili lozinku za prvi pristup, kliknite na link ispod:</p>
                                    <p><a href='{link}' style='background-color: #007bff; color: white; padding: 10px 15px; text-decoration: none; border-radius: 5px;'>Postavi lozinku</a></p>
                                    <p>Link za kreiranje lozinke važi 24 sata.</p>
                                    <br/>
                                    <p>S poštovanjem,<br/>Dabel.rs</p>";

                    await _emailSender.SendEmailAsync(kreirajKorisnika.Email, "Aktivacija naloga", body);

                    // idUloge 4 je 'PODKORISNIK'
                    string upisiDozvolu = @"INSERT INTO UlogeKorisnici (idKorisnika, idUloge) VALUES (@idKorisnika, 4)";

                    using (var ulogeCMD = new SqlCommand(upisiDozvolu, conn))
                    {
                        ulogeCMD.Parameters.AddWithValue("@idKorisnika", idKorisnika);
                        await ulogeCMD.ExecuteNonQueryAsync();
                    }

                        return Ok(new { message = "Korisnik je uspešno kreiran i email za aktivaciju je poslat." });
                }
                catch (Exception ex)
                {
                    return StatusCode(500, new { message = "Greška na serveru", detalji = ex.Message });
                }
            }
        }

        [HttpPut("PromeniPodkorisnika")]
        public async Task<IActionResult> PromeniPodkorisnika([FromBody] PromenaPodatakaKorisnikaDTO korisnikDTO)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            try
            {
                using (var conn = new SqlConnection(konekcija))
                {
                    await conn.OpenAsync();

                    string query = @"UPDATE PartnerKorisnici SET Telefon = @Telefon, Email = @Email WHERE KorisnickoIme = @KorisnickoIme";


                    // Ako lozinka nije prazna, dodajemo je u upit
                    if (!string.IsNullOrEmpty(korisnikDTO.Lozinka))
                    {
                        query = @"UPDATE PartnerKorisnici SET Lozinka = @Lozinka, Telefon = @Telefon, Email = @Email WHERE KorisnickoIme = @KorisnickoIme";
                    }

                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@KorisnickoIme", korisnikDTO.KorisnickoIme);
                        cmd.Parameters.AddWithValue("@Telefon", korisnikDTO.Telefon);
                        cmd.Parameters.AddWithValue("@Email", korisnikDTO.Email);

                        if (!string.IsNullOrEmpty(korisnikDTO.Lozinka))
                        {
                            cmd.Parameters.AddWithValue("@Lozinka", korisnikDTO.Lozinka);
                        }

                        var result = await cmd.ExecuteNonQueryAsync();
                        // azuriramo i lokaciju na loginpodaci
                        string loginLokacija = @"UPDATE LoginPodaci SET Lokacija = @Lokacija WHERE KorisnickoIme = @KorisnickoIme";

                        using (var loginCmd = new SqlCommand(loginLokacija, conn))
                        {
                            loginCmd.Parameters.AddWithValue("@KorisnickoIme", korisnikDTO.KorisnickoIme);
                            loginCmd.Parameters.AddWithValue("@Lokacija", korisnikDTO.Lokacija);

                            var loginResult = await loginCmd.ExecuteNonQueryAsync();
                            if (loginResult == 0)
                            {
                                return NotFound(new { message = "Login podaci nisu pronađeni" });
                            }
                        }


                        if (result > 0)
                        {
                            if (!string.IsNullOrEmpty(korisnikDTO.Lozinka))
                            {
                                string loginQuery = @"UPDATE LoginPodaci SET Lozinka = @Lozinka WHERE KorisnickoIme = @KorisnickoIme";

                                using (var loginCmd = new SqlCommand(loginQuery, conn))
                                {
                                    loginCmd.Parameters.AddWithValue("@KorisnickoIme", korisnikDTO.KorisnickoIme);
                                    loginCmd.Parameters.AddWithValue("@Lozinka", korisnikDTO.Lozinka);

                                    var loginResult = await loginCmd.ExecuteNonQueryAsync();
                                    if (loginResult == 0)
                                    {
                                        return NotFound(new { message = "Login podaci nisu pronađeni" });
                                    }
                                }
                            }
                            return Ok(new { message = "Podaci korisnika su uspešno ažurirani" });
                        }
                        else
                        {
                            return NotFound(new { message = "Korisnik nije pronađen ili podaci su isti kao prethodni" });
                        }
                    }
                }
            }
            catch (SqlException sqlEx)
            {
                return StatusCode(500, new { message = "Došlo je do greške u bazi podataka.", error = sqlEx.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Došlo je do greške na serveru.", error = ex.Message });
            }
        }

        [HttpDelete("ObrisiKorisnika")]
        public IActionResult ObrisiKorisnika(string KorisnickoIme, string idKorisnika)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (var conn = new SqlConnection(konekcija))
            {
                conn.Open();
                using (var transaction = conn.BeginTransaction())
                {
                    try
                    {
                        string query = @"DELETE FROM PartnerKorisnici WHERE KorisnickoIme = @KorisnickoIme";
                        using (var cmd = new SqlCommand(query, conn, transaction))
                        {
                            cmd.Parameters.AddWithValue("@KorisnickoIme", KorisnickoIme);
                            int rowsAffected = cmd.ExecuteNonQuery();
                            if (rowsAffected == 0)
                            {
                                return NotFound(new { message = "Korisnik nije pronađen" });
                            }
                        }

                        string ukloniLogin = @"DELETE FROM LoginPodaci WHERE KorisnickoIme = @KorisnickoIme";
                        using (var loginCMD = new SqlCommand(ukloniLogin, conn, transaction))
                        {
                            loginCMD.Parameters.AddWithValue("@KorisnickoIme", KorisnickoIme);
                            int loginRowsAffected = loginCMD.ExecuteNonQuery();
                            if (loginRowsAffected == 0)
                            {
                                return NotFound(new { message = "Login podaci nisu pronađeni" });
                            }
                        }

                        string ukloniDozvole = @"DELETE FROM UlogeKorisnici WHERE idKorisnika = @idKorisnika";
                        using (var dozvoleCMD = new SqlCommand(ukloniDozvole, conn, transaction))
                        {
                            dozvoleCMD.Parameters.AddWithValue("@idKorisnika", idKorisnika);
                            int dozvoleRowsAffected = dozvoleCMD.ExecuteNonQuery();
                            if (dozvoleRowsAffected == 0)
                            {
                                return NotFound(new { message = "Dozvole korisnika nisu pronađene" });
                            }
                        }
                        // Ako je sve prošlo
                        transaction.Commit();
                        return Ok(new { message = "Korisnik je uspešno obrisan" });
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        return StatusCode(500, new { message = "Greška na serveru", detalji = ex.Message });
                    }
                }
            }
        }

        [HttpGet("DajPartnerKorisnike")]
        public IActionResult DajPartnerKorisnike(string Partner)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (var conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string query = @"SELECT p.IdKorisnika,p.Email,p.Telefon,p.Partner,p.KorisnickoIme,l.Lokacija 
                FROM PartnerKorisnici p left join loginpodaci l on  p.idKorisnika = l.idKorisnika 
                WHERE p.Partner = @Partner";
            
                using(var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Partner", Partner);
                    using (var reader = cmd.ExecuteReader())
                    {
                        var korisnici = new List<KreirajKorisnikaDTO>();
                        while (reader.Read())
                        {
                            string lokacija = reader.IsDBNull(reader.GetOrdinal("Lokacija")) ? "" : reader.GetString(reader.GetOrdinal("Lokacija"));
                            var korisnik = new KreirajKorisnikaDTO
                            {
                                IdKorisnika = reader.GetString(reader.GetOrdinal("IdKorisnika")),
                                Email = reader.GetString(reader.GetOrdinal("Email")),
                                Telefon = reader.GetString(reader.GetOrdinal("Telefon")),
                                Partner = reader.GetString(reader.GetOrdinal("Partner")),
                                KorisnickoIme = reader.GetString(reader.GetOrdinal("KorisnickoIme")),
                                Lokacija = lokacija
                            };
                            korisnici.Add(korisnik);
                        }
                        return Ok(korisnici);
                    }
                }
            }
        }

    }
}
