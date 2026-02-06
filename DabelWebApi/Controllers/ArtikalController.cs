using System.Data;
using System.Dynamic;
using System.Text.RegularExpressions;
using DabelWebApi.Core.DTO;
using DabelWebApi.Core.DTO.NoviModeli;
using DabelWebApi.Services;
using DocumentFormat.OpenXml.EMMA;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;

namespace DabelWebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ArtikalController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        private readonly IMemoryCache _memoryCache;
        private readonly ICeneServis _cenaService;
        private readonly IPartnerServis _partnerServis;
        public ArtikalController(IConfiguration configuration, IMemoryCache memoryCache, ICeneServis cenaService, IPartnerServis partnerServis)
        {
            _cenaService = cenaService;
            _configuration = configuration;
            _memoryCache = memoryCache;
            _cenaService = cenaService;
            _partnerServis = partnerServis;
        }

        // Sluzi da mapira atribute da budu u formatu koji je laksi za prikaz
        Dictionary<string, string> atributMapiranje = new Dictionary<string, string>
        {
            { "Zavr.obr-boja", "Boja" },
            { "Model", "Model" },
            { "Robna marka", "Robna marka" },
            { "Materijal", "Materijal" },
            { "Pakovanje", "Pakovanje" },
            { "Upotreba", "Upotreba" }
        };

        string OcistiAtribut(string atribut)
        {
            string bezZagrada = Regex.Replace(atribut, @"\([^\)]*\)", "").Trim();
            return bezZagrada;
        }

        [HttpGet("NovopristigliArtikli")]
        public async Task<IActionResult> NovopristigliArtikli(string idPartnera)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            //List<string> asortman = await _partnerServis.DajAsortiman(idPartnera);

            List<string> asortimanNovopristiglo = new List<string>();
            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();

                string query = @"
                    select aso.artikal from PartnerAsortiman aso 
                    inner join NovopristigliArtikli npa on aso.artikal = npa.Artikal 
                    where aso.partner = @Partner  and npa.Datum >= DATEADD(day,-7,current_timestamp)
                    ";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Partner", idPartnera);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        var artikliMap = new Dictionary<string, NovopristigliArtikliDTO>();

                        while (reader.Read())
                        {
                            asortimanNovopristiglo.Add(reader["artikal"].ToString());
                        }
                    }
                }
            }
            List<Cena> cene = await _cenaService.DajCenuAsync(idPartnera, asortimanNovopristiglo);
                

            List<ArtikalDTO> artikli = await DajArtikle(asortimanNovopristiglo);
            List<ArtikalDTO> artikliKonacno = new List<ArtikalDTO>();
            foreach (var artikal in artikli)
            {
                Cena cenaZaArtikal = cene.Find(c => c.idArtikla == artikal.IdArtikla);
                if (cenaZaArtikal != null)
                {
                    CeneDTO cenaDTO = new CeneDTO()
                    {
                        IdArtikla = artikal.IdArtikla,
                        Cena = cenaZaArtikal.OsnovnaCena,
                        Akcija = new AkcijeDTO()
                        {
                            IdArtikla = artikal.IdArtikla,
                            Cena = cenaZaArtikal.AkcijskaCena,
                            Kolicina = (int)cenaZaArtikal.Kolicina,
                            DatumOd = DateTime.Now,
                            DatumDo = DateTime.Now.AddDays(5)
                        }
                    };
                    artikal.ArtikalCene.Add(cenaDTO);
                    artikliKonacno.Add(artikal);
                }
            }
            return Ok(artikliKonacno);

        }

                            //var idArtikla = reader["idArtikla"].ToString();

                            //// Ako artikal već postoji, dodaj cene i atribute
                            //if (!artikliMap.TryGetValue(idArtikla, out var artikal))
                            //{
                            //    // Ako artikal nije u mapiranju, kreiraj novi artikal
                            //    artikal = new NovopristigliArtikliDTO
                            //    {
                            //        Artikal = idArtikla,
                            //        Kolicina = reader["Kolicina"].ToString(),
                                    
                            //        Datum = reader.GetDateTime(reader.GetOrdinal("Datum")),
                            //        Naziv = reader["Naziv"]?.ToString(),
                            //        KolZaIzdavanje = reader.GetInt32(reader.GetOrdinal("KolZaIzdavanje")),
                            //        JM = reader["JM"].ToString(),
                            //        ArtikalCene = new List<CeneDTO>(),
                            //        ArtikalAtributi = new List<ArtikalAtributDTO>()
                            //    };

                            //    // Dodaj artikal u mapu
                            //    artikliMap[idArtikla] = artikal;
                            //}

                        //// Dodaj cenu ako još nije dodata
                        //if (reader["Cena"] != DBNull.Value)
                        //{
                        //    var cena = reader.GetDouble(reader.GetOrdinal("Cena"));
                        //    // Proveravamo da li je cena već dodata
                        //    if (!artikal.ArtikalCene.Any(c => c.Cena == cena))
                        //    {
                        //        artikal.ArtikalCene.Add(new CeneDTO
                        //        {
                        //            Cena = cena
                        //        });
                        //    }
                        //}

                        // Dodaj atribute ako još nisu dodati
                        //if (reader["ImeAtributa"] != DBNull.Value)
                        //{
                        //    var imeAtributa = OcistiAtribut(reader["ImeAtributa"].ToString());
                        //    if (atributMapiranje.ContainsKey(imeAtributa))
                        //    {
                        //        imeAtributa = atributMapiranje[imeAtributa];
                        //    }

                        //    // Proveravamo da li je atribut već dodat
                        //    if (!artikal.ArtikalAtributi.Any(a => a.ImeAtributa == imeAtributa && a.Vrednost == reader["Vrednost"].ToString()))
                        //    {
                        //        artikal.ArtikalAtributi.Add(new ArtikalAtributDTO
                        //        {
                        //            ImeAtributa = imeAtributa,
                        //            Vrednost = reader["Vrednost"].ToString()
                        //        });
                        //    }
                        //}
                        //}

                        //List<KeyValuePair<string,NovopristigliArtikliDTO>> listaArtikalaHes  =  artikliMap.ToList();
                        //List<string> listaArtikala = new List<string>();
                        //listaArtikalaHes.ForEach(a => { listaArtikala.Add(a.Key); });

                        //List<Cena> listaCena =   await _cenaService.DajCenuAsync(idPartnera, listaArtikala);
                        //foreach(var cena in listaCena)
                        //{
                        //    CeneDTO novopristigaoCena =  artikliMap[cena.idArtikla].ArtikalCene.Find(a=>a.Id == cena.idArtikla);
                        //    novopristigaoCena.Cena = cena.OsnovnaCena;
                        //    novopristigaoCena.Akcija.Cena = cena.AkcijskaCena;
                        //    novopristigaoCena.Akcija.Kolicina = (int)cena.Kolicina;
                        //    novopristigaoCena.Akcija.RegularnaCena = cena.OsnovnaCena;
                        //    novopristigaoCena.Akcija.DatumDo = DateTime.Now.AddDays(5);
                        //    novopristigaoCena.Akcija.DatumOd = DateTime.Now;

                    //}


                    //var result = new
                    //{
                    //    artikli = artikliMap.Values.ToList(),
                    //    totalCount = artikliMap.Count
                    //};

        //            return Ok(result);
        //            }
        //        }
        //    }
        //}

        [HttpGet("ArtikalDatumKupovine")]
        public IActionResult ArtikalDatumKupovine(string idPartnera, string? idArtikla)
        {
            if (string.IsNullOrEmpty(idPartnera))
            {
                return BadRequest(new { poruka = "idPartnera je obavezan" });
            }

            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();

                // Ako je prosleđen artikl – vraća samo poslednju kupovinu
                if (!string.IsNullOrEmpty(idArtikla))
                {
                    string query = @"
                        SELECT TOP 1  Ik.DatumPoslednjeKupovine, Artikal.IdArtikla, Artikal.Naziv, Ik.Kolicina
                        FROM IstorijaKupovine Ik 
                        LEFT JOIN Artikal ON Artikal.IdArtikla = Ik.IdArtikla 
                        WHERE Ik.IdPartnera = @idPartnera AND Ik.IdArtikla = @idArtikla
                        ORDER BY Ik.DatumPoslednjeKupovine DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@idPartnera", idPartnera);
                        cmd.Parameters.AddWithValue("@idArtikla", idArtikla);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                return Ok(new
                                {
                                    datumPoslednjeKupovine = (DateTime?)null,
                                    naziv = (string?)null,
                                    kolicina = (int?)null,
                                    idArtikla = idArtikla
                                });
                            }

                            var datum = reader.GetDateTime(reader.GetOrdinal("DatumPoslednjeKupovine"));
                            var naziv = reader.GetString(reader.GetOrdinal("Naziv"));
                            var kolicina = reader.GetInt32(reader.GetOrdinal("Kolicina"));
                            var idArtiklaRez = reader.GetString(reader.GetOrdinal("IdArtikla"));

                            return Ok(new
                            {
                                datumPoslednjeKupovine = datum,
                                naziv = naziv,
                                kolicina = kolicina,
                                idArtikla = idArtiklaRez
                            });
                        }
                    }
                }
                else
                {
                    // Ako nije prosleđen artikl – vraća listu poslednjih kupovina po artiklu
                    string query = @"
                        WITH PoslednjeKupovine AS (
                            SELECT ik.*, a.Naziv,
                                   ROW_NUMBER() OVER (PARTITION BY ik.IdArtikla ORDER BY ik.DatumPoslednjeKupovine DESC) AS rn
                            FROM IstorijaKupovine ik
                            LEFT JOIN Artikal a ON a.IdArtikla = ik.IdArtikla
                            WHERE ik.IdPartnera = @idPartnera
                        )
                        SELECT pk.IdArtikla, pk.DatumPoslednjeKupovine, pk.Kolicina, pk.Naziv
                        FROM PoslednjeKupovine pk
                        WHERE pk.rn = 1
                        ORDER BY pk.DatumPoslednjeKupovine DESC;";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@idPartnera", idPartnera);

                        List<object> rezultati = new List<object>();

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                rezultati.Add(new
                                {
                                    idArtikla = reader.GetString(reader.GetOrdinal("IdArtikla")),
                                    datumPoslednjeKupovine = reader.GetDateTime(reader.GetOrdinal("DatumPoslednjeKupovine")),
                                    kolicina = reader.GetInt32(reader.GetOrdinal("Kolicina")),
                                    naziv = reader.GetString(reader.GetOrdinal("Naziv"))
                                });
                            }
                        }

                        return Ok(rezultati);
                    }
                }
            }
        }


        [HttpGet("DajNajprodavanije")]
        public IActionResult DajNajprodavanije(string idPartnera)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string query = "SELECT TOP 10 ik.IdArtikla, a.Naziv, SUM(ik.Kolicina) AS UkupnoProdato FROM IstorijaKupovine ik JOIN PartnerAsortiman pa ON pa.artikal = ik.IdArtikla " +
                    "AND pa.partner = ik.IdPartnera JOIN Artikal a ON a.IdArtikla = ik.IdArtikla WHERE ik.IdPartnera = @idPartnera GROUP BY ik.IdArtikla, a.Naziv ORDER BY UkupnoProdato DESC;";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@idPartnera", idPartnera);
                    cmd.CommandTimeout = 120;

                    List<object> rezultati = new List<object>();

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            rezultati.Add(new
                            {
                                IdArtikla = reader.GetString(reader.GetOrdinal("IdArtikla")),
                                Naziv = reader.GetString(reader.GetOrdinal("Naziv")),
                                UkupnoProdato = reader.GetInt32(reader.GetOrdinal("UkupnoProdato")),
                            });
                        }
                    }
                    if (rezultati.Count == 0)
                    {
                        return NotFound("Nema prodajnih artikala za ovog partnera");
                    }
                    conn.Close();
                    return Ok(rezultati);
                }
            }
        }
        
        [HttpGet("PartnerAkcije")]
        public async Task<IActionResult> PartnerAkcije(
            [FromQuery] string idPartnera = null,
            [FromQuery] string idKorisnika = null
        )
        {
            if (string.IsNullOrEmpty(idPartnera) || string.IsNullOrEmpty(idKorisnika))
            {
                return BadRequest("idPartnera i idKorisnika su obavezni.");
            }

            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (var conn = new SqlConnection(konekcija))
            {
                conn.Open();

                string query = @"
                SELECT 
                    Artikal.IdArtikla, Artikal.Naziv, Artikal.BarKod, Artikal.JM, Artikal.KolZaIzdavanje, 
                    ArtikalSkladiste.Kolicina, ArtikalCena.Cena as RegularnaCena, Akcije.Cena, 
                    Akcije.DatumDo, Akcije.DatumOd, Akcije.Kolicina as AkcijaKolicina, Akcije.partner,
                    ArtikalAtribut.ImeAtributa, ArtikalAtribut.Vrednost, PoslednjaKupovina.DatumPoslednjeKupovine, PoslednjaKupovina.KupljenaKolicina 
                FROM Akcije 
                LEFT JOIN Partner ON Akcije.partner = Partner.IdPartnera 
                LEFT JOIN Artikal ON Akcije.IdArtikla = Artikal.IdArtikla
                OUTER APPLY (
                    SELECT TOP 1 DatumPoslednjeKupovine, Kolicina as KupljenaKolicina
                    FROM IstorijaKupovine
                    WHERE IstorijaKupovine.IdArtikla = Akcije.IdArtikla
                    ORDER BY DatumPoslednjeKupovine DESC
                ) AS PoslednjaKupovina
                LEFT JOIN ArtikalCena ON Akcije.IdArtikla = ArtikalCena.IdArtikla
                LEFT JOIN LoginPodaci ON Akcije.partner = LoginPodaci.Partner
                LEFT JOIN ArtikalSkladiste ON Akcije.IdArtikla = ArtikalSkladiste.IdArtikla
                LEFT JOIN ArtikalAtribut ON Akcije.IdArtikla = ArtikalAtribut.IdArtikla
                WHERE Partner.IdPartnera = @idPartnera
                    AND LoginPodaci.IdKorisnika = @idKorisnika
                    AND Akcije.Cena <> 0
                    AND ArtikalAtribut.ImeAtributa IN 
                        ('Pakovanje(10)', 'Upotreba(9)', 'Zavr.obr-boja(6)', 'Robna marka(7)', 'Materijal(5)', 'Model(4)')
                ";

                using (var command = new SqlCommand(query, conn))
                {
                    command.Parameters.AddWithValue("@idPartnera", idPartnera);
                    command.Parameters.AddWithValue("@idKorisnika", idKorisnika);
                    command.CommandTimeout = 120;

                    using (var reader = command.ExecuteReader())
                    {
                        var akcije = new List<ArtikalDTO>();

                        while (reader.Read())
                        {
                            string idArtikla = reader["IdArtikla"].ToString();

                            var postojeciArtikal = akcije.FirstOrDefault(a => a.IdArtikla == idArtikla);

                            if (postojeciArtikal == null)
                            {
                                postojeciArtikal = new ArtikalDTO
                                {
                                    IdArtikla = idArtikla,
                                    Naziv = reader.GetString(reader.GetOrdinal("Naziv")),
                                    Barkod = reader.GetString(reader.GetOrdinal("BarKod")),
                                    JM = reader.GetString(reader.GetOrdinal("JM")),
                                    KolZaIzdavanje = reader.GetInt32(reader.GetOrdinal("KolZaIzdavanje")),
                                    Kolicina = reader.GetString(reader.GetOrdinal("Kolicina")),
                                    ArtikalCene = new List<CeneDTO>
                            {
                                new CeneDTO
                                {
                                    Cena = reader.GetDouble(reader.GetOrdinal("RegularnaCena")),
                                    Akcija = new AkcijeDTO
                                    {
                                        IdArtikla = idArtikla,
                                        Cena = reader.GetDouble(reader.GetOrdinal("Cena")),
                                        DatumOd = reader.GetDateTime(reader.GetOrdinal("DatumOd")),
                                        DatumDo = reader.GetDateTime(reader.GetOrdinal("DatumDo")),
                                        Kolicina = reader.GetInt32(reader.GetOrdinal("AkcijaKolicina"))
                                    }
                                }
                            },
                                    ArtikalAtributi = new List<ArtikalAtributDTO>(),
                                    ArtikalIstorija = new List<ArtikalIstorijaDTO>()
                                };

                                akcije.Add(postojeciArtikal);
                            }

                            if (!reader.IsDBNull(reader.GetOrdinal("DatumPoslednjeKupovine")))
                            {
                                postojeciArtikal.ArtikalIstorija.Add(new ArtikalIstorijaDTO
                                {
                                    idArtikla = postojeciArtikal.IdArtikla,
                                    DatumPoslednjeKupovine = reader.GetDateTime(reader.GetOrdinal("DatumPoslednjeKupovine")),
                                    Kolicina = reader.GetInt32(reader.GetOrdinal("KupljenaKolicina"))
                                });
                            }

                            var imeAtributa = OcistiAtribut(reader.GetString(reader.GetOrdinal("ImeAtributa")));
                            var vrednost = reader.GetString(reader.GetOrdinal("Vrednost"));

                            if (!postojeciArtikal.ArtikalAtributi.Any(attr =>
                                attr.ImeAtributa == imeAtributa && attr.Vrednost == vrednost))
                            {
                                postojeciArtikal.ArtikalAtributi.Add(new ArtikalAtributDTO
                                {
                                    ImeAtributa = imeAtributa,
                                    Vrednost = vrednost
                                });
                            }
                        }

                        List<string> listaArtikala = new List<string>();
                        akcije.ForEach(a => { listaArtikala.Add(a.IdArtikla); });

                        List<Cena> listaCena = await _cenaService.DajCenuAsync(idPartnera, listaArtikala);
                        foreach (var cena in listaCena)
                        {
                            foreach(var artikal in akcije)
                            {
                                if(cena.idArtikla == artikal.IdArtikla)
                                {
                                    artikal.ArtikalCene[0].Cena = cena.OsnovnaCena;
                                    artikal.ArtikalCene[0].Akcija.Cena = cena.AkcijskaCena;
                                    artikal.ArtikalCene[0].Akcija.Kolicina = (int)cena.Kolicina;
                                    artikal.ArtikalCene[0].Akcija.DatumOd = DateTime.Now;
                                    artikal.ArtikalCene[0].Akcija.DatumDo = DateTime.Now.AddDays(5);

                                }

                            }

                        }

                        if (akcije.Count == 0)
                        {
                            return NotFound("Nema akcija za ovog partnera.");
                        }

                        var rezultat = new
                        {
                            akcije = listaCena,
                            totalCount = listaCena.Count
                        };

                        return Ok(rezultat);
                    }
                }
            }
        }

        [HttpGet("PartnerAkcijeNovo")]
        public async Task<IActionResult> PartnerAkcijeNovo(
            [FromQuery] string idPartnera = null,
            [FromQuery] string idKorisnika = null
        )
        {
            if (string.IsNullOrEmpty(idPartnera) || string.IsNullOrEmpty(idKorisnika))
            {
                return BadRequest("idPartnera i idKorisnika su obavezni.");
            }
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            dynamic korisnikInfo  = new MiniKorisnikInfo();
            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string query = "select top 1 IdKorisnika,Partner,Lokacija from LoginPodaci where IdKorisnika = @IdKorisnika ";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@IdKorisnika", idKorisnika);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            korisnikInfo = new MiniKorisnikInfo()
                            {
                                IdKorisnika = reader.GetString(reader.GetOrdinal("IdKorisnika")),
                                Partner = reader.GetString(reader.GetOrdinal("Partner")),
                                Lokacija = reader["Lokacija"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Lokacija")) : "",
                            };
                        }
                    }
                }
            }
            List<string> asortimanPartnera =  await _partnerServis.DajAsortiman(korisnikInfo.Partner, korisnikInfo.Lokacija);
            List<Cena> cene = await _cenaService.DajNaAkcijiAsync(idPartnera, asortimanPartnera);
            List<string> artikliNaAkciji = new List<string>();
            foreach(var cena in cene)
            {
                artikliNaAkciji.Add(cena.idArtikla);
            }

            List<ArtikalDTO> artikli = await DajArtikle(artikliNaAkciji);
            foreach(var artikal in artikli)
            {
                Cena cenaZaArtikal = cene.Find(c => c.idArtikla == artikal.IdArtikla);
                if(cenaZaArtikal != null)
                {
                    CeneDTO cenaDTO = new CeneDTO()
                    {
                        IdArtikla = artikal.IdArtikla,
                        Cena = cenaZaArtikal.OsnovnaCena,
                        Akcija = new AkcijeDTO()
                        {
                            IdArtikla = artikal.IdArtikla,
                            Cena = cenaZaArtikal.AkcijskaCena,
                            Kolicina = (int)cenaZaArtikal.Kolicina,
                            DatumOd = DateTime.Now,
                            DatumDo = DateTime.Now.AddDays(5)
                        }
                    };
                    artikal.ArtikalCene.Add(cenaDTO);
                }
            }
            return Ok(artikli);
        }

        [HttpPost("ProveriValidnost")]
        public async  Task<IActionResult> ProveriValidnost([FromBody] ProveraValidnostiDTO request)
        {
            if (request == null)
                return BadRequest("Pogrešan zahtev.");

            if (string.IsNullOrWhiteSpace(request.partner))
                return BadRequest("IdPartnera je obavezno polje.");

            if ((request.Ids == null || !request.Ids.Any()) &&
                (request.BarKod == null || !request.BarKod.Any()))
            {
                return BadRequest("Niste poslali ni Id, ni barkod za proveru.");
            }

            var artikli = new List<object>();
            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();

                var queryParts = new List<string>();
                var parameters = new List<SqlParameter>();

                // 👇 OBAVEZNO: dodaj partnera
                parameters.Add(new SqlParameter("@idPartnera", SqlDbType.VarChar) { Value = request.partner });

                // --- filter po ID artiklima ---
                if (request.Ids != null && request.Ids.Any())
                {
                    var idParams = request.Ids.Select((id, i) =>
                    {
                        var paramName = $"@id{i}";
                        parameters.Add(new SqlParameter(paramName, SqlDbType.VarChar) { Value = id });
                        return paramName;
                    });
                    queryParts.Add($"A.IdArtikla IN ({string.Join(",", idParams)})");
                }

                // --- filter po barkodovima ---
                if (request.BarKod != null && request.BarKod.Any())
                {
                    var barKodParams = request.BarKod.Select((bar, i) =>
                    {
                        var paramName = $"@bar{i}";
                        parameters.Add(new SqlParameter(paramName, SqlDbType.VarChar) { Value = bar });
                        return paramName;
                    });
                    queryParts.Add($"A.BarKod IN ({string.Join(",", barKodParams)})");
                }

                string filterUslov = string.Join(" OR ", queryParts);

                string query = $@"
                SELECT 
                    A.IdArtikla,
                    A.BarKod,
                    ISNULL(ASk.Kolicina, 0) AS Kolicina
                FROM PartnerAsortiman PA
                INNER JOIN Artikal A ON PA.Artikal = A.IdArtikla
                LEFT JOIN ArtikalSkladiste ASk ON ASk.IdArtikla = A.IdArtikla 
                LEFT JOIN LoginPodaci LP ON PA.partner = LP.Partner 
                WHERE LP.IdKorisnika = @idPartnera
                {(filterUslov.Length > 0 ? "AND (" + filterUslov + ")" : "")}";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddRange(parameters.ToArray());

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            artikli.Add(new
                            {
                                idArtikla = reader["IdArtikla"].ToString(),
                                barKod = reader["BarKod"].ToString(),
                                kolicina = Convert.ToInt32(reader["Kolicina"]),
                            });
                        }
                    }
                }
            }
            return Ok(new { artikli });

        }


        [HttpGet("DajArtikalPoId")]
        public async Task<IActionResult> DajArtikalId([FromQuery] List<string> ids, [FromQuery] string? idKorisnika = null)
        {
            if (ids == null || !ids.Any())
                return BadRequest("Lista ID-ijeva je prazna");


            
            // Lista asortimana za partnera

            //_partnerServis.DajAsortiman();

            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();
                //dohvati partnera po korisniku
                string query1 = @"SELECT Partner FROM LoginPodaci WHERE IdKorisnika = @idKorisnika";
                string idPartnera = string.Empty;
                using (SqlCommand finKartaCMD = new SqlCommand(query1, conn))
                {
                    finKartaCMD.Parameters.AddWithValue("@idKorisnika", idKorisnika);
                    idPartnera = (string)finKartaCMD.ExecuteScalar();
                }
                //dohvati lokaciju po korisniku
                var rezul = new object();
                string query2 = @"SELECT Lokacija FROM loginPodaci WHERE IdKorisnika = @idKorisnika";
                string lokacija = string.Empty;
                using (SqlCommand komanda = new SqlCommand(query2, conn))
                {
                    komanda.Parameters.AddWithValue("@idKorisnika", idKorisnika);
                    rezul = komanda.ExecuteScalar();
                    lokacija = DBNull.Value == rezul ? "" : (string)rezul;
                }
                List<string> asortiman = await _partnerServis.DajAsortiman(idPartnera, lokacija);

                string pronasao = string.Empty;
                pronasao = asortiman.Find(a=> a == ids[0]);
                if (string.IsNullOrEmpty(pronasao)){ return BadRequest("Artikal nije u asortimanu"); }

                var parametri = ids.Select((id, index) => new SqlParameter($"@id{index}", id)).ToList();

                if (!string.IsNullOrEmpty(idPartnera))
                {
                    parametri.Add(new SqlParameter("@idPartnera", idPartnera));
                }

                string query = @"
        SELECT 
            artikal.*, 
            ArtikalSkladiste.Kolicina, 
            POA.Status, 
            ArtikalCena.*, 
            Akcije.IdArtikla, 
            Akcije.Cena as AkcijskaCena, 
            Akcije.DatumOd, 
            Akcije.DatumDo, 
            Akcije.Kolicina as AkcijskaKolicina, 
            ArtikalAtribut.* 
        FROM artikal 
        INNER JOIN ArtikalCena ON artikal.IdArtikla = ArtikalCena.IdArtikla 
        LEFT JOIN ArtikalSkladiste ON Artikal.IdArtikla = ArtikalSkladiste.IdArtikla 
        LEFT JOIN POA ON Artikal.IdArtikla = POA.IdArtikla 
        LEFT JOIN ArtikalAtribut ON Artikal.IdArtikla = ArtikalAtribut.IdArtikla 
        LEFT JOIN Akcije ON Artikal.IdArtikla = Akcije.IdArtikla 
            AND (CURRENT_TIMESTAMP BETWEEN Akcije.DatumOd AND Akcije.DatumDo OR Akcije.IdArtikla IS NULL)
            AND (@idPartnera IS NULL OR Akcije.partner = @idPartnera)
        WHERE Artikal.IdArtikla IN (" + string.Join(",", parametri.Select(p => p.ParameterName)) + ");";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddRange(parametri.ToArray());

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        var artikli = new Dictionary<string, ArtikalDTO>();

                        while (reader.Read())
                        {
                            var idArtikla = reader["IdArtikla"].ToString();

                            if (!artikli.ContainsKey(idArtikla))
                            {
                                artikli[idArtikla] = new ArtikalDTO
                                {
                                    IdArtikla = idArtikla,
                                    Naziv = reader["Naziv"].ToString(),
                                    Barkod = reader["BarKod"].ToString(),
                                    JM = reader["JM"].ToString(),
                                    KategorijaId = reader["KategorijaId"].ToString(),
                                    Kolicina = reader["Kolicina"].ToString(),
                                    Status = reader["Status"].ToString(),
                                    KolZaIzdavanje = reader.GetInt32(reader.GetOrdinal("KolZaIzdavanje")),
                                    ArtikalCene = new List<CeneDTO>(),
                                    ArtikalAtributi = new List<ArtikalAtributDTO>()
                                };
                            }

                            // Cena – dodaj samo jednom
                            if (!artikli[idArtikla].ArtikalCene.Any())
                            {
                                var cenaDTO = new CeneDTO
                                {
                                    Id = reader["Id"].ToString(),
                                    IdCenovnika = reader["IdCenovnika"].ToString(),
                                    ValutaISO = reader["ValutaISO"].ToString(),
                                    IdArtikla = idArtikla,
                                    Cena = reader["Cena"] != DBNull.Value ? Convert.ToDouble(reader["Cena"]) : 0,
                                    Akcija = new AkcijeDTO
                                    {
                                        IdArtikla = idArtikla,
                                        Cena = reader["AkcijskaCena"] != DBNull.Value ? Convert.ToDouble(reader["AkcijskaCena"]) : 0,
                                        DatumOd = reader["DatumOd"] != DBNull.Value ? Convert.ToDateTime(reader["DatumOd"]) : DateTime.MinValue,
                                        DatumDo = reader["DatumDo"] != DBNull.Value ? Convert.ToDateTime(reader["DatumDo"]) : DateTime.MinValue,
                                        Kolicina = reader["AkcijskaKolicina"] != DBNull.Value ? Convert.ToInt32(reader["AkcijskaKolicina"]) : 0
                                    }
                                };

                                artikli[idArtikla].ArtikalCene.Add(cenaDTO);
                            }

                            // Atributi – izbegni duplikate
                            if (reader["ImeAtributa"] != DBNull.Value)
                            {
                                var imeAtributa = OcistiAtribut(reader["ImeAtributa"].ToString());

                                if (atributMapiranje.ContainsKey(imeAtributa))
                                {
                                    imeAtributa = atributMapiranje[imeAtributa];
                                }

                                var vrednost = reader["Vrednost"]?.ToString() ?? "";

                                var postoji = artikli[idArtikla].ArtikalAtributi.Any(a =>
                                    a.ImeAtributa == imeAtributa &&
                                    a.Vrednost == vrednost);

                                if (!postoji)
                                {
                                    artikli[idArtikla].ArtikalAtributi.Add(new ArtikalAtributDTO
                                    {
                                        IdArtikla = idArtikla,
                                        ImeAtributa = imeAtributa,
                                        Vrednost = vrednost
                                    });
                                }
                            }
                        }

                        List<string> listaArtikala = new List<string>();


                        List<KeyValuePair<string, ArtikalDTO>> listaArtikalaHes = artikli.ToList();
                        List<string> listaArtikalaa = new List<string>();
                        listaArtikalaHes.ForEach(a => { listaArtikalaa.Add(a.Key); });

                        List<Cena> listaCena = await _cenaService.DajCenuAsync(idPartnera, listaArtikalaa);
                        foreach (var cena in listaCena)
                        {
                            CeneDTO novopristigaoCena = artikli[cena.idArtikla].ArtikalCene.Find(a => a.IdArtikla == cena.idArtikla);
                            novopristigaoCena.Cena = cena.OsnovnaCena;
                            novopristigaoCena.Akcija.Cena = cena.AkcijskaCena;
                            novopristigaoCena.Akcija.Kolicina = (int)cena.Kolicina;
                            novopristigaoCena.Akcija.RegularnaCena = cena.OsnovnaCena;
                            novopristigaoCena.Akcija.DatumDo = DateTime.Now.AddDays(5);
                            novopristigaoCena.Akcija.DatumOd = DateTime.Now;

                        }

                        var rezultati = artikli.Values.ToList();

                        return rezultati.Any() ? Ok(rezultati) : NotFound("Artikli sa datim ID-jevima nisu pronađeni.");
                    }
                }
            }
        }

        [HttpGet("DajArtikalCene")]
        public IActionResult DajArtikalCene(string? grupa, string? podgrupa)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (var connection = new SqlConnection(konekcija))
            {
                connection.Open();
                string query = @"
                SELECT 
                    a.IdArtikla,
                    a.Naziv,
                    ac.Cena,
                    aa.ImeAtributa,
                    aa.Vrednost
                FROM Artikal a
                LEFT JOIN ArtikalCena ac ON a.IdArtikla = ac.IdArtikla
                LEFT JOIN ArtikalAtribut aa ON a.IdArtikla = aa.IdArtikla
                WHERE aa.ImeAtributa IN ('Grupa(1)', 'Podgrupa(2)')";

                var podaci = new List<(string IdArtikla, string Naziv, double Cena, string Atribut, string Vrednost)>();

                using (var cmd = new SqlCommand(query, connection))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var idArtikla = reader.GetString(reader.GetOrdinal("IdArtikla"));
                        var naziv = reader.GetString(reader.GetOrdinal("Naziv"));
                        var cena = reader["Cena"] != DBNull.Value ? Convert.ToDouble(reader["Cena"]) : 0;
                        var imeAtributa = reader["ImeAtributa"].ToString();
                        var vrednost = reader["Vrednost"].ToString();

                        podaci.Add((idArtikla, naziv, cena, imeAtributa, vrednost));
                    }
                }

                var artikli = podaci
                    .GroupBy(p => new { p.IdArtikla, p.Naziv, p.Cena })
                    .Select(g =>
                    {
                        var grupaVal = g.FirstOrDefault(x => x.Atribut == "Grupa(1)").Vrednost;
                        var podgrupaVal = g.FirstOrDefault(x => x.Atribut == "Podgrupa(2)").Vrednost;

                        return new
                        {
                            IdArtikla = g.Key.IdArtikla,
                            Naziv = g.Key.Naziv,
                            Cena = g.Key.Cena,
                            Grupa = grupaVal,
                            PodGrupa = podgrupaVal
                        };
                    })
                    .Where(x =>
                        (string.IsNullOrEmpty(grupa) || x.Grupa == grupa) &&
                        (string.IsNullOrEmpty(podgrupa) || x.PodGrupa == podgrupa))
                    .ToList();

                return Ok(artikli);
            }
        }


        [HttpGet("PristizanjeArtikla")]
        public IActionResult PristizanjeArtikla([FromQuery] string idArtikla)
        {
            if (string.IsNullOrEmpty(idArtikla))
            {
                return BadRequest(new { poruka = "idArtikla je obavezan." });
            }

            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            using (var connection = new SqlConnection(konekcija))
            {
                connection.Open();

                string upit = @"SELECT TOP 1 Datum, Kolicina FROM ArtikalPristizanje WHERE Artikal = @idArtikla AND Datum >= GETDATE() ORDER BY Datum ASC";

                using (var command = new SqlCommand(upit, connection))
                {
                    command.Parameters.AddWithValue("@idArtikla", idArtikla);

                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            DateTime datum = reader.GetDateTime(reader.GetOrdinal("Datum"));
                            string kolicina = reader.GetString(reader.GetOrdinal("Kolicina"));
                            return Ok(new { datumPonovnogStanja = datum, kolicina = kolicina });
                        }
                    }
                }
            }
            return Ok(new { datumPonovnogStanja = (DateTime?)null, kolicina = (string)null, poruka = "Nema planiranog pristizanja za dati artikal." });
        }


        [HttpGet("DajSveId-jeve")]
        public IActionResult DajSveID()
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            List<string> artikliIds = new List<string>();
            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string query = "select idArtikla from Artikal";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            artikliIds.Add(reader.GetString(0));
                        }
                    }
                }
                return Ok(artikliIds);
            }
        }

        // Koristi se za search artikala na webu
        [HttpGet("DajFilterArtikle")]
        public IActionResult DajFilterArtikle(
        string idPartnera = null,
        string idKorisnika = null,
        int batchSize = 1000,
        string? lastId = null,
        string? naziv = null,
        [FromQuery] string[]? Kategorija = null,
        [FromQuery] string[]? PodKategorija = null,
        string? jedinicaMere = null,
        [FromQuery] string[]? Materijal = null,
        [FromQuery] string[]? Model = null,
        [FromQuery] string[]? Pakovanje = null,
        [FromQuery] string[]? RobnaMarka = null,
        [FromQuery] string[]? Upotreba = null,
        [FromQuery] string[]? Boja = null)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();

                var conditions = new List<string>();
                var cmd = new SqlCommand();
                cmd.Connection = conn;

                if (string.IsNullOrEmpty(idPartnera) || string.IsNullOrEmpty(idKorisnika))
                {
                    return BadRequest("Ovo polje je obavezno");
                }
                //dohvatam korisnika partnera
                conditions.Add(@"LoginPodaci.partner= @idPartnera AND LoginPodaci.idKorisnika = @idKorisnika");
                cmd.Parameters.AddWithValue("@idPartnera", idPartnera);
                cmd.Parameters.AddWithValue("@idKorisnika", idKorisnika);
                if (idPartnera != idKorisnika)
                {
                    conditions.Add(@"LoginPodaci.Lokacija = PartnerAsortiman.lokacija");
                }

                if (!string.IsNullOrEmpty(naziv))
                {
                    cmd.Parameters.AddWithValue("@search", $"%{naziv}%");
                    conditions.Add(@"(
                    artikal.Naziv COLLATE Latin1_General_CI_AI LIKE @search
                    OR artikal.BarKod LIKE @search
                    OR artikal.IdArtikla LIKE @search
                    )");
                }

                if (Kategorija != null && Kategorija.Length > 0)
                {
                    var katParams = new List<string>();
                    for (int i = 0; i < Kategorija.Length; i++)
                    {
                        string paramName = $"@kat{i}";
                        katParams.Add(paramName);
                        cmd.Parameters.AddWithValue(paramName, Kategorija[i]);
                    }
                    conditions.Add($@"artikal.IdArtikla IN (SELECT IdArtikla FROM ArtikalAtribut WHERE ImeAtributa = 'Grupa(1)' AND Vrednost IN ({string.Join(", ", katParams)}))");
                }

                if (PodKategorija != null && PodKategorija.Length > 0)
                {
                    var pkatParams = new List<string>();
                    for (int i = 0; i < PodKategorija.Length; i++)
                    {
                        string paramName = $"@pkat{i}";
                        pkatParams.Add(paramName);
                        cmd.Parameters.AddWithValue(paramName, PodKategorija[i]);
                    }
                    conditions.Add($@"artikal.IdArtikla IN (SELECT IdArtikla FROM ArtikalAtribut WHERE ImeAtributa = 'Podgrupa(2)' AND Vrednost IN ({string.Join(", ", pkatParams)}))");
                }

                if (!string.IsNullOrEmpty(jedinicaMere))
                {
                    cmd.Parameters.AddWithValue("@jm", jedinicaMere);
                    conditions.Add("artikal.JM = @jm");
                }

                if (Materijal != null && Materijal.Length > 0)
                {
                    var matParams = new List<string>();
                    for (int i = 0; i < Materijal.Length; i++)
                    {
                        string paramName = $"@mat{i}";
                        matParams.Add(paramName);
                        cmd.Parameters.AddWithValue(paramName, Materijal[i]);
                    }
                    conditions.Add($@"artikal.IdArtikla IN (SELECT IdArtikla FROM ArtikalAtribut WHERE ImeAtributa = 'Materijal(5)' AND Vrednost IN ({string.Join(", ", matParams)}))");
                }

                if (Pakovanje != null && Pakovanje.Length > 0)
                {
                    var pakParams = new List<string>();
                    for (int i = 0; i < Pakovanje.Length; i++)
                    {
                        string paramName = $"@pak{i}";
                        pakParams.Add(paramName);
                        cmd.Parameters.AddWithValue(paramName, Pakovanje[i]);
                    }
                    conditions.Add($@"artikal.IdArtikla IN (
        SELECT IdArtikla FROM ArtikalAtribut WHERE ImeAtributa = 'Pakovanje(10)' AND Vrednost IN ({string.Join(", ", pakParams)})
    )");
                }

                if (RobnaMarka != null && RobnaMarka.Length > 0)
                {
                    var rmParams = new List<string>();
                    for (int i = 0; i < RobnaMarka.Length; i++)
                    {
                        string paramName = $"@rm{i}";
                        rmParams.Add(paramName);
                        cmd.Parameters.AddWithValue(paramName, RobnaMarka[i]);
                    }
                    conditions.Add($@"artikal.IdArtikla IN (
        SELECT IdArtikla FROM ArtikalAtribut WHERE ImeAtributa = 'Robna marka(7)' AND Vrednost IN ({string.Join(", ", rmParams)})
    )");
                }

                if (Upotreba != null && Upotreba.Length > 0)
                {
                    var upParams = new List<string>();
                    for (int i = 0; i < Upotreba.Length; i++)
                    {
                        string paramName = $"@up{i}";
                        upParams.Add(paramName);
                        cmd.Parameters.AddWithValue(paramName, Upotreba[i]);
                    }
                    conditions.Add($@"artikal.IdArtikla IN (
        SELECT IdArtikla FROM ArtikalAtribut WHERE ImeAtributa = 'Upotreba(9)' AND Vrednost IN ({string.Join(", ", upParams)})
    )");
                }

                if (Boja != null && Boja.Length > 0)
                {
                    var bojaParams = new List<string>();
                    for (int i = 0; i < Boja.Length; i++)
                    {
                        string paramName = $"@boja{i}";
                        bojaParams.Add(paramName);
                        cmd.Parameters.AddWithValue(paramName, Boja[i]);
                    }
                    conditions.Add($@"artikal.IdArtikla IN (SELECT IdArtikla FROM ArtikalAtribut WHERE ImeAtributa = 'Zavr.obr-boja(6)' AND Vrednost IN ({string.Join(", ", bojaParams)}))");
                }



                void AddInCondition(string columnName, string paramPrefix, string[]? values)
                {
                    if (values != null && values.Length > 0)
                    {
                        var paramNames = new List<string>();
                        for (int i = 0; i < values.Length; i++)
                        {
                            string paramName = $"@{paramPrefix}{i}";
                            paramNames.Add(paramName);
                            cmd.Parameters.AddWithValue(paramName, values[i]);
                        }
                        conditions.Add($"artikal.{columnName} IN ({string.Join(", ", paramNames)})");
                    }
                }

                string query = $@"SELECT TOP (@batchSize) 
                artikal.IdArtikla, artikal.Naziv, artikal.BarKod, artikal.JM, artikal.KategorijaId, ArtikalCena.Cena, ArtikalAtribut.IdArtikla AS AtributIdArtikla,
                ArtikalAtribut.ImeAtributa, ArtikalAtribut.Vrednost FROM artikal 
                INNER JOIN ArtikalCena ON artikal.IdArtikla = ArtikalCena.IdArtikla
                INNER JOIN ArtikalAtribut ON artikal.IdArtikla = ArtikalAtribut.IdArtikla
                INNER JOIN PartnerAsortiman ON Artikal.IdArtikla = PartnerAsortiman.artikal
                INNER JOIN LoginPodaci ON LoginPodaci.Partner = PartnerAsortiman.partner
";

                if (conditions.Count > 0)
                {
                    query += " where " + string.Join(" AND ", conditions);
                }

                query += " ORDER BY artikal.IdArtikla";

                cmd.CommandText = query;
                cmd.Parameters.AddWithValue("@batchSize", batchSize);

                var artikliDict = new Dictionary<string, ArtikalDTO>();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var idArtikla = reader["IdArtikla"].ToString();

                        if (!artikliDict.TryGetValue(idArtikla, out var artikal))
                        {
                            artikal = new ArtikalDTO
                            {
                                IdArtikla = idArtikla,
                                Naziv = reader["Naziv"].ToString(),
                                Barkod = reader["BarKod"].ToString(),
                                JM = reader["JM"].ToString(),
                                KategorijaId = reader["KategorijaId"].ToString(),
                                ArtikalCene = new List<CeneDTO>
                        {
                            new CeneDTO
                            {
                                Cena = Convert.ToDouble(reader["Cena"])
                            }
                        },
                                ArtikalAtributi = new List<ArtikalAtributDTO>()
                            };
                            artikliDict[idArtikla] = artikal;
                        }

                        if (reader["AtributIdArtikla"] != DBNull.Value)
                        {
                            var atribut = new ArtikalAtributDTO
                            {
                                IdArtikla = reader["AtributIdArtikla"].ToString(),
                                ImeAtributa = reader["ImeAtributa"].ToString(),
                                Vrednost = reader["Vrednost"].ToString()
                            };
                            artikal.ArtikalAtributi.Add(atribut);
                        }
                    }
                }

                var artikli = artikliDict.Values.ToList();

                return Ok(new
                {
                    BatchSize = batchSize,
                    LastReturnedId = artikli.LastOrDefault()?.IdArtikla,
                    Items = artikli
                });
            }
        }

        [HttpGet("ArtikalAtributi")]
        public IActionResult GetArtikalAtributi(string kategorija, string? podkategorija, string idPartnera)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            var kategorijeArtikli = new Dictionary<string, List<ArtikalAtributDTO>>();  // Ovaj ostaje kao prvi, za grupu

            using (SqlConnection conn1 = new SqlConnection(konekcija))
            {
                conn1.Open();

                // Prvi upit: Daj artikle sa 'Grupa(1)' za zadatu kategoriju
                string query1 = @"
        SELECT DISTINCT at.IdArtikla, at.ImeAtributa, at.Vrednost
        FROM ArtikalAtribut at
        LEFT JOIN PartnerAsortiman pa ON at.IdArtikla = pa.artikal
        LEFT JOIN Artikal a ON at.IdArtikla = a.IdArtikla
        LEFT JOIN ArtikalKategorija ak ON a.KategorijaId = ak.IdKategorije
        WHERE at.ImeAtributa = 'Grupa(1)'
        AND at.Vrednost COLLATE Latin1_General_CI_AS = @kategorija
        AND pa.partner = @idPartnera";

                List<string> idArtikli = new List<string>();

                using (SqlCommand cmd1 = new SqlCommand(query1, conn1))
                {
                    cmd1.Parameters.AddWithValue("@kategorija", kategorija);
                    cmd1.Parameters.AddWithValue("@idPartnera", idPartnera);

                    using (SqlDataReader reader1 = cmd1.ExecuteReader())
                    {
                        while (reader1.Read())
                        {
                            string idArtikla = reader1["IdArtikla"].ToString();
                            idArtikli.Add(idArtikla);
                        }
                    }
                }

                // Ako nismo našli artikle, vraćamo prazno
                if (idArtikli.Count == 0)
                {
                    return Ok(new Dictionary<string, List<ArtikalAtributDTO>>());
                }

                // Kreiranje dinamičkog SQL-a za drugi upit
                string query2 = @"
        SELECT DISTINCT at.IdArtikla, at.ImeAtributa, at.Vrednost
        FROM ArtikalAtribut at
        WHERE at.IdArtikla IN ({0})
        AND at.ImeAtributa IN ('Pakovanje(10)', 'Model(4)', 'Zavr.obr-boja(6)', 'Materijal(5)', 'Upotreba(9)', 'Robna marka(7)')";

                // Kreiraj string sa svim idArtiklima
                string idArtikliList = string.Join(",", idArtikli.Select(id => $"'{id}'"));

                // Zameni {0} u queryju sa generisanim stringom
                query2 = string.Format(query2, idArtikliList);

                // Promeni ime ovog objekta
                var atributiArtikla = new Dictionary<string, List<ArtikalAtributDTO>>(); // Promenio ime

                using (SqlConnection conn2 = new SqlConnection(konekcija))
                {
                    conn2.Open();

                    using (SqlCommand cmd2 = new SqlCommand(query2, conn2))
                    {
                        using (SqlDataReader reader2 = cmd2.ExecuteReader())
                        {
                            while (reader2.Read())
                            {
                                string idArtikla = reader2["IdArtikla"].ToString();
                                string imeAtributa = reader2["ImeAtributa"].ToString();
                                string vrednost = reader2["Vrednost"].ToString();

                                if (!atributiArtikla.ContainsKey(idArtikla))
                                {
                                    atributiArtikla[idArtikla] = new List<ArtikalAtributDTO>();
                                }

                                atributiArtikla[idArtikla].Add(new ArtikalAtributDTO
                                {
                                    IdArtikla = idArtikla,
                                    ImeAtributa = imeAtributa,
                                    Vrednost = vrednost
                                });
                            }
                        }
                    }
                }

                return Ok(atributiArtikla); // I ovde se vraća objekat sa promenjenim imenom
            }
        }

        [HttpGet("DajArtikleSaPaginacijomNovo")]
        public async Task<IActionResult> DajArtikleSaPaginacijomNovoAsync(string? naziv = null,
            [FromQuery] string[]? JM = null,
            [FromQuery] string? Kategorija = null,
            [FromQuery] string? PodKategorija = null,
            [FromQuery] string[]? Materijal = null,
            [FromQuery] string[]? Pakovanje = null,
            [FromQuery] string[]? RobnaMarka = null,
            [FromQuery] string[]? Upotreba = null,
            [FromQuery] string[]? Boja = null,
            [FromQuery] string[]? Model = null,
            string idPartnera = null,
            string idKorisnika = null,
            string sortKey = "naziv",
            string sortOrder = "asc",
            decimal? minCena = null,
            decimal? maxCena = null)
        {
            if (string.IsNullOrEmpty(idPartnera) || string.IsNullOrEmpty(idKorisnika) || string.IsNullOrEmpty(Kategorija))
            {
                return BadRequest("idPartnera, idKorisnika i kategorija su obavezni.");
            }
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            //dohvatamo podatke o korisniku
            dynamic korisnikInfo = new MiniKorisnikInfo();
            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string query = "select top 1 IdKorisnika,Partner,Lokacija from LoginPodaci where IdKorisnika = @IdKorisnika ";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@IdKorisnika", idKorisnika);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            korisnikInfo = new MiniKorisnikInfo()
                            {
                                IdKorisnika = reader.GetString(reader.GetOrdinal("IdKorisnika")),
                                Partner = reader.GetString(reader.GetOrdinal("Partner")),
                                Lokacija = reader["Lokacija"] != DBNull.Value ? reader.GetString(reader.GetOrdinal("Lokacija")) : "",
                            };
                        }
                    }
                }
            }
            //dohvatamo asortiman partnera
            List<string> asortimanPartnera = await _partnerServis.DajAsortiman(korisnikInfo.Partner, korisnikInfo.Lokacija);
            //dohvatamo artikle iz kategorije
            string uslov = string.Empty;
            if (!string.IsNullOrEmpty(PodKategorija))
            {
                uslov = $" where ImeAtributa = 'Podgrupa(2)' and vrednost = '{PodKategorija}' ";
            }
            else 
            {                
                uslov = $" where ImeAtributa = 'Grupa(1)' and vrednost = '{Kategorija}' ";
            }

            if (asortimanPartnera.Count > 0)
            {
                uslov += " and idArtikla in ( ";
                foreach (var artikalId in asortimanPartnera)
                {
                    uslov += $" '{artikalId}' ,";
                }
                uslov = uslov.Substring(0, uslov.Length - 1);
                uslov += ")";
            }
            
            List<string> artikliIds = new List<string>();
            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string query = "select IdArtikla from ArtikalAtribut  ";
                query += uslov;
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            artikliIds.Add(reader["IdArtikla"].ToString());
                        }
                    }
                }
            }
            List<Cena> cene = await _cenaService.DajCenuAsync(idPartnera, artikliIds);
            List<string> artikliNaAkciji = new List<string>();
            foreach (var cena in cene)
            {
                artikliNaAkciji.Add(cena.idArtikla);
            }

            List<ArtikalDTO> artikli = await DajArtikle(artikliNaAkciji);
            foreach (var artikal in artikli)
            {
                Cena cenaZaArtikal = cene.Find(c => c.idArtikla == artikal.IdArtikla);
                if (cenaZaArtikal != null)
                {
                    CeneDTO cenaDTO = new CeneDTO()
                    {
                        IdArtikla = artikal.IdArtikla,
                        Cena = cenaZaArtikal.OsnovnaCena,
                        Akcija = new AkcijeDTO()
                        {
                            IdArtikla = artikal.IdArtikla,
                            Cena = cenaZaArtikal.AkcijskaCena,
                            Kolicina = (int)cenaZaArtikal.Kolicina,
                            DatumOd = DateTime.Now,
                            DatumDo = DateTime.Now.AddDays(5)
                        }
                    };
                    artikal.ArtikalCene.Add(cenaDTO);
                }
            }
            return Ok(artikli);
        }
       [HttpGet("DajArtikleSaPaginacijom")]
        public async Task<IActionResult> DajArtikleSaPaginacijomAsync(
            string? naziv = null,
            [FromQuery] string[]? JM = null,
            [FromQuery] string[]? Kategorija = null,
            [FromQuery] string[]? PodKategorija = null,
            [FromQuery] string[]? Materijal = null,
            [FromQuery] string[]? Pakovanje = null,
            [FromQuery] string[]? RobnaMarka = null,
            [FromQuery] string[]? Upotreba = null,
            [FromQuery] string[]? Boja = null,
            [FromQuery] string[]? Model = null,
            string idPartnera = null,
            string idKorisnika = null,
            string sortKey = "naziv",
            string sortOrder = "asc",
            decimal? minCena = null,
            decimal? maxCena = null)
        {
            // Validation checks
            if (string.IsNullOrEmpty(idPartnera))
            {
                return BadRequest("idPartnera je obavezan");
            }

            // Sorting logic
            string sortColumn = "art.Naziv";
            if (sortKey.ToLower() == "cena")
            {
                sortColumn = "ac.Cena";
            }
            var artikliMap2 = new Dictionary<string, ArtikalDTO>();


            string sortDirection = sortOrder.ToLower() == "desc" ? "DESC" : "ASC";

            string konekcija = _configuration.GetConnectionString("DefaultConnection");

            // Count query (sada samo za prebrojavanje, ali nije potrebna za paginaciju)
            string countQuery = $@"
                SELECT COUNT(DISTINCT art.IdArtikla)
                FROM artikal art
                LEFT JOIN ArtikalAtribut aa ON art.IdArtikla = aa.IdArtikla
                LEFT JOIN ArtikalCena ac ON art.IdArtikla = ac.IdArtikla
                WHERE art.IdArtikla IN (
                    SELECT DISTINCT Artikal 
                    FROM PartnerAsortiman 
                    WHERE partner = @idPartnera
                )
                {BuildFilterCondition("Kategorija", Kategorija, "Grupa")}
                {BuildFilterCondition("Model", Model, "Model")}
                {BuildFilterCondition("PodKategorija", PodKategorija, "Podgrupa")}
                {BuildFilterCondition("Materijal", Materijal, "Materijal")}
                {BuildFilterCondition("Pakovanje", Pakovanje, "Pakovanje")}
                {BuildFilterCondition("RobnaMarka", RobnaMarka, "RobnaMarka")}
                {BuildFilterCondition("Upotreba", Upotreba, "Upotreba")}
                {BuildFilterCondition("Boja", Boja, "Zavr.obr-boja")}
                {BuildPriceRangeCondition(minCena, maxCena)} -- Dodajemo uslov za cenu
                ";

            // Main query
            string query = $@"
                SELECT art.*, ars.Kolicina, ac.Cena,
                    CASE 
                        WHEN CHARINDEX('(', aa.ImeAtributa) > 0 
                            THEN LEFT(aa.ImeAtributa, CHARINDEX('(', aa.ImeAtributa) - 1)
                        ELSE aa.ImeAtributa
                    END AS ImeAtributa,
                    aa.Vrednost
                FROM artikal art
                LEFT JOIN ArtikalCena ac ON art.IdArtikla = ac.IdArtikla
                LEFT JOIN ArtikalAtribut aa ON art.IdArtikla = aa.IdArtikla
                    AND aa.ImeAtributa IN (
                        'Grupa(1)', 'Podgrupa(2)', 'Materijal(5)', 'Model(4)', 
                        'Pakovanje(10)', 'Robna Marka(7)', 'Upotreba(9)', 'Zavr.obr-boja(6)'
                    )
                LEFT JOIN ArtikalSkladiste ars ON art.IdArtikla = ars.IdArtikla
                WHERE art.IdArtikla IN (
                    SELECT DISTINCT Artikal 
                    FROM PartnerAsortiman 
                    WHERE partner = @idPartnera
                )
                {BuildFilterCondition("Kategorija", Kategorija, "Grupa")}
                {BuildFilterCondition("Model", Model, "Model")}
                {BuildFilterCondition("PodKategorija", PodKategorija, "Podgrupa")}
                {BuildFilterCondition("Materijal", Materijal, "Materijal")}
                {BuildFilterCondition("Pakovanje", Pakovanje, "Pakovanje")}
                {BuildFilterCondition("RobnaMarka", RobnaMarka, "RobnaMarka")}
                {BuildFilterCondition("Upotreba", Upotreba, "Upotreba")}
                {BuildFilterCondition("Boja", Boja, "Zavr.obr-boja")}
                {BuildPriceRangeCondition(minCena, maxCena)} -- Dodajemo uslov za cenu
                ORDER BY {sortColumn} {sortDirection}
                ";

            using (var conn = new SqlConnection(konekcija))
            {
                conn.Open();

                // Execute the count query (opcionalno, za brojanje ukupnog broja artikala, ali se više ne koristi za paginaciju)
                int totalCount = 0;
                using (var countCmd = new SqlCommand(countQuery, conn))
                {
                    countCmd.Parameters.AddWithValue("@idPartnera", idPartnera);

                    if (minCena.HasValue)
                    {
                        countCmd.Parameters.AddWithValue("@minCena", minCena.Value);
                    }
                    if (maxCena.HasValue)
                    {
                        countCmd.Parameters.AddWithValue("@maxCena", maxCena.Value);
                    }

                    // Add filter parameters dynamically
                    AddFilterParams(countCmd, "JM", JM);
                    AddFilterParams(countCmd, "Kategorija", Kategorija);
                    AddFilterParams(countCmd, "PodKategorija", PodKategorija);
                    AddFilterParams(countCmd, "Materijal", Materijal);
                    AddFilterParams(countCmd, "Pakovanje", Pakovanje);
                    AddFilterParams(countCmd, "RobnaMarka", RobnaMarka);
                    AddFilterParams(countCmd, "Upotreba", Upotreba);
                    AddFilterParams(countCmd, "Boja", Boja);
                    AddFilterParams(countCmd, "Model", Model);

                    totalCount = (int)countCmd.ExecuteScalar();
                }

                // Execute the main query
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@idPartnera", idPartnera);

                    // Dodajemo parametre za cenu
                    if (minCena.HasValue)
                    {
                        cmd.Parameters.AddWithValue("@minCena", minCena.Value);
                    }
                    if (maxCena.HasValue)
                    {
                        cmd.Parameters.AddWithValue("@maxCena", maxCena.Value);
                    }

                    // Add filter parameters dynamically for the main query
                    AddFilterParams(cmd, "JM", JM);
                    AddFilterParams(cmd, "Kategorija", Kategorija);
                    AddFilterParams(cmd, "PodKategorija", PodKategorija);
                    AddFilterParams(cmd, "Materijal", Materijal);
                    AddFilterParams(cmd, "Pakovanje", Pakovanje);
                    AddFilterParams(cmd, "RobnaMarka", RobnaMarka);
                    AddFilterParams(cmd, "Upotreba", Upotreba);
                    AddFilterParams(cmd, "Boja", Boja);
                    AddFilterParams(cmd, "Model", Model);
                    var artikliMap = new Dictionary<string, ArtikalDTO>();
                    using (var reader = cmd.ExecuteReader())
                    {
                        

                        while (reader.Read())
                        {
                            string idArtikla = reader["IdArtikla"].ToString();

                            if (!artikliMap.TryGetValue(idArtikla, out var artikal))
                            {
                                artikal = new ArtikalDTO
                                {
                                    IdArtikla = idArtikla,
                                    Naziv = reader.GetString(reader.GetOrdinal("Naziv")),
                                    Barkod = reader["BarKod"].ToString(),
                                    JM = reader["JM"].ToString(),
                                    KategorijaId = reader["KategorijaId"].ToString(),
                                    Kolicina = reader["Kolicina"]?.ToString() ?? "",
                                    KolZaIzdavanje = reader["KolZaIzdavanje"] != DBNull.Value ? Convert.ToInt32(reader["KolZaIzdavanje"]) : 0,
                                    ArtikalCene = new List<CeneDTO>(),
                                    ArtikalAtributi = new List<ArtikalAtributDTO>()
                                };

                                if (reader["Cena"] != DBNull.Value)
                                {
                                    artikal.ArtikalCene.Add(new CeneDTO
                                    {
                                        Cena = reader.GetDouble(reader.GetOrdinal("Cena"))
                                    });
                                }

                                artikliMap[idArtikla] = artikal;
                            }

                            if (reader["ImeAtributa"] != DBNull.Value && reader["Vrednost"] != DBNull.Value)
                            {
                                artikal.ArtikalAtributi.Add(new ArtikalAtributDTO
                                {
                                    ImeAtributa = reader["ImeAtributa"].ToString(),
                                    Vrednost = reader["Vrednost"].ToString()
                                });
                            }
                        }
                        


                    }
                    //dohvati lokaciju po korisniku
                    string proveraFinKarte = @"SELECT Lokacija FROM loginPodaci WHERE IdKorisnika = @idKorisnika";
                    var rezul = new object();
                    string lokacija = string.Empty;
                    using (SqlCommand finKartaCMD = new SqlCommand(proveraFinKarte, conn))
                    {
                        finKartaCMD.Parameters.AddWithValue("@idPartnera", idPartnera);
                        finKartaCMD.Parameters.AddWithValue("@idKorisnika", idKorisnika);
                        rezul = finKartaCMD.ExecuteScalar();
                        lokacija = DBNull.Value == rezul ? "" : (string)rezul;
                    }

                    List<string> asortiman = await _partnerServis.DajAsortiman(idPartnera, lokacija);
                    foreach (var artikal in asortiman)
                    {
                        if (artikliMap.ContainsKey(artikal))
                        {
                            ArtikalDTO temp = new ArtikalDTO();
                            artikliMap.TryGetValue(artikal, out temp);
                            artikliMap2.Add(artikal, temp);
                        }
                    }
                    return Ok(new
                    {
                        artikli = artikliMap2.Values.ToList(),
                        totalCount = totalCount  // Broj artikala, i dalje vraćamo ukupan broj artikala
                    });
                }
            }
        }

        private string BuildPriceRangeCondition(decimal? minCena, decimal? maxCena)
        {
            if (minCena.HasValue && maxCena.HasValue)
            {
                return $"AND ac.Cena BETWEEN @minCena AND @maxCena";
            }
            else if (minCena.HasValue)
            {
                return $"AND ac.Cena >= @minCena";
            }
            else if (maxCena.HasValue)
            {
                return $"AND ac.Cena <= @maxCena";
            }
            return string.Empty; // Nema opsega cene
        }

        private string BuildJMCondition(string[]? JM)
        {
            if (JM != null && JM.Length > 0)
            {
                var inClause = string.Join(",", JM.Select((v, i) => $"@JM{i}"));
                return $@" AND art.JM IN ({inClause})";
            }
            return string.Empty;
        }

        private string BuildFilterCondition(string paramName, string[]? values, string attributeType)
        {
            if (values != null && values.Length > 0)
            {
                var inClause = string.Join(",", values.Select((v, i) => $"@{paramName}{i}"));
                return $@" AND EXISTS (
            SELECT 1 FROM ArtikalAtribut aa2 
            WHERE aa2.IdArtikla = art.IdArtikla 
            AND aa2.ImeAtributa LIKE '%{attributeType}%'
            AND aa2.Vrednost IN ({inClause})
        )";
            }
            return string.Empty;
        }

        private void AddFilterParams(SqlCommand cmd, string paramName, string[]? values)
        {
            if (values != null && values.Length > 0)
            {
                for (int i = 0; i < values.Length; i++)
                {
                    cmd.Parameters.AddWithValue($"@{paramName}{i}", values[i]);
                }
            }
        }





        [HttpGet("Test")]
        public IActionResult Test(
                    int page = 1,
                    int pageSize = 8,
                    string? naziv = null,
                    [FromQuery] string[]? JM = null,
                    [FromQuery] string[]? Kategorija = null,
                    [FromQuery] string[]? PodKategorija = null,
                    [FromQuery] string[]? Materijal = null,
                    [FromQuery] string[]? Pakovanje = null,
                    [FromQuery] string[]? RobnaMarka = null,
                    [FromQuery] string[]? Upotreba = null,
                    [FromQuery] string[]? Boja = null,
                    [FromQuery] string[]? Model = null,
                    string idPartnera = null,
                    string sortKey = "naziv",
                    string sortOrder = "asc"
                )
        {
            if (string.IsNullOrEmpty(idPartnera))
                return BadRequest("ID partnera je obavezan.");

            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                conn.Open();

                var cmd = new SqlCommand();
                cmd.Connection = conn;

                var joins = new List<string>
                {
                   "INNER JOIN PartnerAsortiman ON artikal.IdArtikla = PartnerAsortiman.artikal",
                   "LEFT JOIN ArtikalSkladiste ON artikal.IdArtikla = ArtikalSkladiste.IdArtikla"
                };

                var conditions = new List<string>
                {
                   "artikal.Naziv IS NOT NULL AND artikal.Naziv <> ''",
                   "PartnerAsortiman.partner = @IdPartnera",
                };
                cmd.Parameters.AddWithValue("@IdPartnera", idPartnera);

                if (!string.IsNullOrEmpty(naziv))
                {
                    cmd.Parameters.AddWithValue("@naziv", $"%{naziv}%");
                    conditions.Add("(artikal.Naziv LIKE @naziv OR artikal.BarKod LIKE @naziv OR artikal.IdArtikla LIKE @naziv)");
                }

                if (JM != null && JM.Length > 0)
                {
                    var jmParamNames = new List<string>();
                    for (int i = 0; i < JM.Length; i++)
                    {
                        var paramName = $"@jm{i}";
                        jmParamNames.Add(paramName);
                        cmd.Parameters.AddWithValue(paramName, JM[i]);
                    }
                    conditions.Add($"artikal.JM IN ({string.Join(", ", jmParamNames)})");
                }

                void AddAtributJoin(string alias, string imeAtributa, string[]? vrednosti)
                {
                    if (vrednosti != null && vrednosti.Length > 0)
                    {
                        joins.Add($"INNER JOIN ArtikalAtribut AS {alias} ON {alias}.IdArtikla = artikal.IdArtikla AND {alias}.ImeAtributa = '{imeAtributa}'");

                        var paramNames = new List<string>();
                        for (int i = 0; i < vrednosti.Length; i++)
                        {
                            var paramName = $"@{alias}{i}";
                            paramNames.Add(paramName);
                            cmd.Parameters.AddWithValue(paramName, vrednosti[i]);
                        }
                        conditions.Add($"{alias}.Vrednost IN ({string.Join(", ", paramNames)})");
                    }
                }

                AddAtributJoin("KatAtribut", "Grupa(1)", Kategorija);
                AddAtributJoin("PodKatAtribut", "Podgrupa(2)", PodKategorija);
                AddAtributJoin("Materijal", "Materijal(5)", Materijal);
                AddAtributJoin("Model", "Model(4)", Model);
                AddAtributJoin("Pakovanje", "Pakovanje(10)", Pakovanje);
                AddAtributJoin("RobnaMarka", "Robna marka(7)", RobnaMarka);
                AddAtributJoin("Upotreba", "Upotreba(9)", Upotreba);
                AddAtributJoin("Boja", "Zavr.obr-boja(6)", Boja);

                // Validacija i priprema sortiranja
                var allowedSortKeys = new List<string> { "naziv", "cena" };
                if (!allowedSortKeys.Contains(sortKey.ToLower()))
                    sortKey = "naziv";

                sortOrder = sortOrder.ToLower() == "desc" ? "DESC" : "ASC";

                string orderByColumn = sortKey.ToLower() switch
                {
                    "cena" => "MIN(CAST(ArtikalCena.Cena AS FLOAT))", // uzimamo minimalnu cenu ako ih ima više
                    _ => "artikal.Naziv"
                };

                int offset = (page - 1) * pageSize;

                // Dodajemo LEFT JOIN na ArtikalCena radi sortiranja po ceni
                if (sortKey.ToLower() == "cena")
                    joins.Add("LEFT JOIN ArtikalCena ON artikal.IdArtikla = ArtikalCena.IdArtikla");

                string paginatedArtikliQuery = $@"
                   SELECT artikal.IdArtikla, artikal.Naziv, artikal.BarKod, artikal.JM, artikal.KategorijaId, ArtikalSkladiste.Kolicina
                   FROM artikal
                   {string.Join("\n", joins)}
                   WHERE {string.Join(" AND ", conditions)}
                   GROUP BY artikal.IdArtikla, artikal.Naziv, artikal.BarKod, artikal.JM, artikal.KategorijaId, ArtikalSkladiste.Kolicina
                   ORDER BY {orderByColumn} {sortOrder}
                   OFFSET @offset ROWS FETCH NEXT @pageSize ROWS ONLY";

                cmd.CommandText = paginatedArtikliQuery;
                cmd.Parameters.AddWithValue("@offset", offset);
                cmd.Parameters.AddWithValue("@pageSize", pageSize);

                var artikli = new List<ArtikalDTO>();
                var artikalIds = new List<string>();

                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var artikal = new ArtikalDTO
                        {
                            IdArtikla = reader["IdArtikla"].ToString(),
                            Naziv = reader["Naziv"].ToString(),
                            Barkod = reader["BarKod"].ToString(),
                            JM = reader["JM"].ToString(),
                            KategorijaId = reader["KategorijaId"].ToString(),
                            Kolicina = reader["Kolicina"].ToString(),
                            ArtikalCene = new List<CeneDTO>(),
                            ArtikalAtributi = new List<ArtikalAtributDTO>()
                        };
                        artikli.Add(artikal);
                        artikalIds.Add(artikal.IdArtikla);
                    }
                }

                if (artikalIds.Count == 0)
                {
                    return Ok(new
                    {
                        Items = new List<ArtikalDTO>(),
                        CurrentPage = page,
                        PageSize = pageSize,
                        TotalCount = 0,
                        TotalPages = 0
                    });
                }

                string artikalIdsParams = string.Join(", ", artikalIds.Select((id, idx) => $"@id{idx}"));
                var cenaCmd = new SqlCommand("", conn);
                for (int i = 0; i < artikalIds.Count; i++)
                {
                    cenaCmd.Parameters.AddWithValue($"@id{i}", artikalIds[i]);
                }

                cenaCmd.CommandText = $@"
                   SELECT c.IdArtikla, c.Cena, ac.Cena AS AkcijskaCena, ac.DatumOd, ac.DatumDo, ac.Kolicina AS KolicinaAkcije 
                   FROM ArtikalCena c
                   LEFT JOIN Akcije ac ON c.IdArtikla = ac.IdArtikla 
                           AND ac.partner = @idPartnera AND ac.DatumOd < CURRENT_TIMESTAMP AND ac.DatumDo > CURRENT_TIMESTAMP
                   WHERE c.IdArtikla IN ({artikalIdsParams})
                   GROUP BY c.IdArtikla, c.Cena, ac.Cena, ac.DatumOd, ac.DatumDo, ac.Kolicina";

                var cenaMap = new Dictionary<string, List<CeneDTO>>();
                cenaCmd.Parameters.AddWithValue("@idPartnera", idPartnera);
                using (var reader = cenaCmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        string idArtikla = reader["IdArtikla"].ToString();
                        double cena = reader["Cena"] == DBNull.Value ? 0 : Convert.ToDouble(reader["Cena"]);

                        AkcijeDTO akcija = null;
                        if (reader["AkcijskaCena"] != DBNull.Value)
                        {
                            akcija = new AkcijeDTO
                            {
                                Cena = Convert.ToDouble(reader.GetOrdinal("")),
                                DatumOd = reader["DatumOd"] == DBNull.Value ? DateTime.MinValue : (DateTime)reader["DatumOd"],
                                DatumDo = reader["DatumDo"] == DBNull.Value ? DateTime.MinValue : (DateTime)reader["DatumDo"],
                                Kolicina = reader["KolicinaAkcije"] == DBNull.Value ? 0 : Convert.ToInt32(reader["KolicinaAkcije"]),
                                IdArtikla = idArtikla
                            };
                        }

                        var cenaDto = new CeneDTO
                        {
                            Cena = cena,
                            Akcija = akcija
                        };

                        if (!cenaMap.ContainsKey(idArtikla))
                            cenaMap[idArtikla] = new List<CeneDTO>();

                        if (!cenaMap[idArtikla].Any(c => c.Cena == cena))
                            cenaMap[idArtikla].Add(cenaDto);
                    }
                }

                string[] dozvoljeniAtributi = new string[]
                {
                   "Grupa(1)", "Podgrupa(2)", "Materijal(5)", "Model(4)", "Pakovanje(10)", "RobnaMarka(7)", "Upotreba(9)", "Zavr.obr-boja(6)"
                };
                var attrParamNames = dozvoljeniAtributi.Select((a, i) => $"@attr{i}").ToArray();

                var atributCmd = new SqlCommand("", conn);
                for (int i = 0; i < artikalIds.Count; i++)
                {
                    atributCmd.Parameters.AddWithValue($"@id{i}", artikalIds[i]);
                }
                for (int i = 0; i < dozvoljeniAtributi.Length; i++)
                {
                    atributCmd.Parameters.AddWithValue(attrParamNames[i], dozvoljeniAtributi[i]);
                }

                atributCmd.CommandText = $@"
                   SELECT IdArtikla, ImeAtributa, Vrednost 
                   FROM ArtikalAtribut 
                   WHERE IdArtikla IN ({artikalIdsParams}) 
                   AND ImeAtributa IN ({string.Join(", ", attrParamNames)})";

                var atributMap = new Dictionary<string, List<ArtikalAtributDTO>>();
                using (var reader = atributCmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var idArtikla = reader["IdArtikla"].ToString();
                        var imeAtributa = reader["ImeAtributa"].ToString();
                        var vrednost = reader["Vrednost"].ToString();

                        var atributDto = new ArtikalAtributDTO
                        {
                            ImeAtributa = imeAtributa,
                            Vrednost = vrednost
                        };

                        if (!atributMap.ContainsKey(idArtikla))
                            atributMap[idArtikla] = new List<ArtikalAtributDTO>();

                        if (!atributMap[idArtikla].Any(a => a.ImeAtributa == imeAtributa && a.Vrednost == vrednost))
                            atributMap[idArtikla].Add(atributDto);
                    }
                }

                foreach (var artikal in artikli)
                {
                    if (cenaMap.TryGetValue(artikal.IdArtikla, out var cene))
                    {
                        artikal.ArtikalCene = cene;
                    }
                    if (atributMap.TryGetValue(artikal.IdArtikla, out var atributi))
                    {
                        artikal.ArtikalAtributi = atributi;
                    }
                }

                string countQuery = $@"
                   SELECT COUNT(DISTINCT artikal.IdArtikla) 
                   FROM artikal 
                   {string.Join("\n", joins)} 
                   WHERE {string.Join(" AND ", conditions)}";

                var countCmd = new SqlCommand(countQuery, conn);
                foreach (SqlParameter p in cmd.Parameters)
                {
                    if (!countCmd.Parameters.Contains(p.ParameterName))
                        countCmd.Parameters.AddWithValue(p.ParameterName, p.Value);
                }

                int totalCount = (int)countCmd.ExecuteScalar();

                return Ok(new
                {
                    Items = artikli,
                    CurrentPage = page,
                    PageSize = pageSize,
                    TotalCount = totalCount,
                    TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
                });
            }
        }

        [HttpGet("DajTest")]
        public async Task<object> DajTest()
        {
            List<string> list = new List<string>();
            list.Add("3398017");
            return await _cenaService.DajCenuAsync("3048", list);
            //string uslov = "idPartnera = 3048";
            //string tabela = "Partner";
            //string polje = "valuta";
            //if (uslov.Length > 0) { uslov = $" where " + uslov; }
            //string konekcija = _configuration.GetConnectionString("DefaultConnection");
            //object vrednost = new object();
            //using (var conn = new SqlConnection(konekcija))
            //{
            //    conn.Open();
            //    string upit = $"select {polje} from {tabela} {uslov}";
            //    using (var cmd = new SqlCommand(upit, conn))
            //    {
            //        vrednost = await cmd.ExecuteScalarAsync();
            //    }
            //}
            //return vrednost;
        }

        private async Task<List<ArtikalDTO>> DajArtikle(List<string> listaArtikala)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            var artikli = new List<ArtikalDTO>();
            using (var conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string query = $@"select a.idArtikla,a.Naziv,a.BarKod,a.JM,a.KategorijaId,a.KolZaIzdavanje, ask.Kolicina 
                 from Artikal a LEFT JOIN ArtikalSkladiste ASk ON ASk.IdArtikla = A.IdArtikla where a.IdArtikla = @Artikal";
                string upitAtributi = $@"select * from ArtikalAtribut where IdArtikla= @Artikal";

                foreach (var artikalId in listaArtikala)
                {
                    using (var cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Artikal", artikalId);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                var artikal = new ArtikalDTO
                                {
                                    IdArtikla = reader["IdArtikla"].ToString(),
                                    Naziv = reader["Naziv"].ToString(),
                                    Barkod = reader["BarKod"].ToString(),
                                    JM = reader["JM"].ToString(),
                                    KategorijaId = reader["KategorijaId"].ToString(),
                                    KolZaIzdavanje = reader["KolZaIzdavanje"] != DBNull.Value ? Convert.ToInt32(reader["KolZaIzdavanje"]) : 0,
                                    Kolicina = reader["Kolicina"]?.ToString() ?? ""
                                };
                                artikli.Add(artikal);
                            }
                        }
                    }

                    using (var cmd = new SqlCommand(upitAtributi, conn))
                    {
                        cmd.Parameters.AddWithValue("@Artikal", artikalId);
                        using (var reader = await cmd.ExecuteReaderAsync())
                        {
                            List<ArtikalAtributDTO> atributi = new List<ArtikalAtributDTO>();
                            while (await reader.ReadAsync())
                            {
                                var atribut = new ArtikalAtributDTO
                                {
                                    IdArtikla = reader["IdArtikla"].ToString(),
                                    ImeAtributa = reader["ImeAtributa"].ToString(),
                                    Vrednost = reader["Vrednost"].ToString()
                                };
                                atributi.Add(atribut);
                            }
                            var artikal = artikli.FirstOrDefault(a => a.IdArtikla == artikalId);
                            artikal.ArtikalAtributi = atributi;
                        }
                    }
                }
            }
            return artikli;
        }

    }
}
