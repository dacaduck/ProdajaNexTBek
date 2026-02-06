using Microsoft.Data.SqlClient;
using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using DabelWebApi.Core.DTO;

namespace DabelWebApi.Services
{
    public class PosaljiNarudzbenicu
    {
        private readonly IEmailSender _emailSender;
        private readonly IConfiguration _configuration;

        public PosaljiNarudzbenicu(IEmailSender emailSender, IConfiguration configuration)
        {
            _emailSender = emailSender;
            _configuration = configuration;
        }

        public async Task PosaljiAsync(DokumentDTO dokument, int brojDokumenta)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            var partnerEmail = string.Empty;
            double rabatPartnera = 0;

            using (SqlConnection conn = new SqlConnection(konekcija))
            {
                await conn.OpenAsync();

                // --- Uzmi email partnera ili podkorisnika ---
                if (dokument.IdKorisnika.Contains("K"))
                {
                    // Ako je podkorisnik → koristi PartnerKorisnici.Email
                    string izvuciEmailPodkorisnika = @"
                        SELECT TOP 1 pk.Email
                        FROM LoginPodaci lp
                        LEFT JOIN PartnerKorisnici pk ON lp.IdKorisnika = pk.IdKorisnika
                        WHERE lp.IdKorisnika = @idKorisnika";

                    using (SqlCommand cmd = new SqlCommand(izvuciEmailPodkorisnika, conn))
                    {
                        cmd.Parameters.AddWithValue("@idKorisnika", dokument.IdKorisnika);
                        partnerEmail = (await cmd.ExecuteScalarAsync()) as string ?? string.Empty;
                    }
                }
                else
                {
                    // Ako je partner → koristi LoginPodaci.KorisnickoIme
                    string izvuciEmailPartnera = @"SELECT KorisnickoIme FROM LoginPodaci WHERE IdKorisnika = @idKorisnika";
                    using (SqlCommand cmd = new SqlCommand(izvuciEmailPartnera, conn))
                    {
                        cmd.Parameters.AddWithValue("@idKorisnika", dokument.IdKorisnika);
                        partnerEmail = (await cmd.ExecuteScalarAsync()) as string ?? string.Empty;
                    }
                }

                // --- Uzmi rabat partnera ---
                string dajRabat = @"SELECT Rabat FROM Rabat WHERE IdPartnera = @idPartnera";
                using (SqlCommand dajRabatCMD = new SqlCommand(dajRabat, conn))
                {
                    dajRabatCMD.Parameters.AddWithValue("@idPartnera", dokument.IdPartnera);
                    var rabatObj = await dajRabatCMD.ExecuteScalarAsync();
                    rabatPartnera = rabatObj != null ? Convert.ToDouble(rabatObj) : 0;
                }

                // --- Uzmi dokument ---
                string dajDokument = @"SELECT * FROM Dokument WHERE BrojDokumenta = @brojDokumenta";
                using (SqlCommand dokumentCMD = new SqlCommand(dajDokument, conn))
                {
                    dokumentCMD.Parameters.AddWithValue("@brojDokumenta", brojDokumenta);

                    using (var reader = await dokumentCMD.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            dokument = new DokumentDTO
                            {
                                BrojDokumenta = reader.GetInt32(reader.GetOrdinal("BrojDokumenta")),
                                IdPartnera = reader.GetString(reader.GetOrdinal("IdPartnera")),
                                IdKomercijaliste = reader.GetString(reader.GetOrdinal("IdKomercijaliste")),
                                Dostava = reader.GetInt32(reader.GetOrdinal("Dostava")),
                                StavkeDokumenata = new List<StavkeDokumentaDTO>()
                            };
                        }
                        else
                        {
                            throw new Exception($"Dokument sa brojem {brojDokumenta} nije pronađen.");
                        }
                    }
                }

                // --- Uzmi stavke dokumenta ---
                string dajStavke = @"SELECT * FROM StavkeDokumenta WHERE BrojDokumenta = @brojDokumenta";
                using (SqlCommand dajStavkaCMD = new SqlCommand(dajStavke, conn))
                {
                    dajStavkaCMD.Parameters.AddWithValue("@brojDokumenta", brojDokumenta);

                    using (var stavkeReader = await dajStavkaCMD.ExecuteReaderAsync())
                    {
                        while (await stavkeReader.ReadAsync())
                        {
                            var stavka = new StavkeDokumentaDTO
                            {
                                Id = stavkeReader.GetInt32(stavkeReader.GetOrdinal("Id")),
                                BrojDokumenta = stavkeReader.GetInt32(stavkeReader.GetOrdinal("BrojDokumenta")),
                                IdArtikla = stavkeReader.GetString(stavkeReader.GetOrdinal("IdArtikla")),
                                NazivArtikla = stavkeReader.GetString(stavkeReader.GetOrdinal("NazivArtikla")),
                                Cena = stavkeReader.GetDouble(stavkeReader.GetOrdinal("Cena")),
                                Kolicina = stavkeReader.GetDouble(stavkeReader.GetOrdinal("Kolicina")),
                                PDV = stavkeReader.GetString(stavkeReader.GetOrdinal("PDV")),
                                UkupnaCena = stavkeReader.GetDouble(stavkeReader.GetOrdinal("UkupnaCena"))
                            };
                            dokument.StavkeDokumenata.Add(stavka);
                        }
                    }
                }
            }

            // --- Provera i suma ---
            if (dokument == null)
                throw new ArgumentNullException(nameof(dokument));

            var ukupnoNerealizovano = dokument.StavkeDokumenata.Sum(s => s.UkupnaCena);
            var ukupnoSaDostavom = ukupnoNerealizovano + (dokument.Dostava ?? 0);

            // --- Naslov i telo mejla ---
            var subject = $"Nova narudžbenica #{brojDokumenta}";
            var body = $@"
            <html>
                <body style='font-family:Arial, sans-serif;'>
                  <h3>Poštovani,</h3>
                  <p>Vaša narudžbenica broj <strong>{brojDokumenta}</strong> je uspešno kreirana.</p>

                  <p>
                    Partner: <b>{dokument.IdPartnera}</b><br/>
                    Komercijalista: <b>{dokument.IdKomercijaliste}</b><br/>
                    Datum: <b>{DateTime.Now:dd.MM.yyyy HH:mm}</b>
                  </p>

                  <h4>Stavke narudžbenice:</h4>
                  <table border='1' cellspacing='0' cellpadding='6' style='border-collapse:collapse;'>
                    <tr style='background-color:#f2f2f2;'>
                      <th>IdArtikla</th>
                      <th>Artikal</th>
                      <th>Količina</th>
                      <th>Cena artikla</th>
                      <th>Rabat</th>
                      <th>PDV</th>
                      <th>Ukupna cena</th>
                    </tr>
                    {string.Join("", dokument.StavkeDokumenata.Select(s =>
                        $"<tr><td>{s.IdArtikla}</td><td>{s.NazivArtikla}</td><td>{s.Kolicina}</td><td>{s.Cena:N2}</td><td>{rabatPartnera}</td><td>{s.PDV}</td><td>{s.UkupnaCena:N2}</td></tr>"))}
                  </table>

                  <p style='margin-top:20px;'>Dostava: <b>{dokument.Dostava} RSD</b></p>
                  <p>Ukupno (sa PDV): <b>{ukupnoSaDostavom:N2} RSD</b></p>

                  <hr/>
                  <p>Srdačan pozdrav,<br/>Vaš Dabel tim</p>
                </body>
            </html>";

            // --- Pošalji mejl ---
            var toEmail = !string.IsNullOrWhiteSpace(partnerEmail)
                ? partnerEmail
                : "dusan.strbac01@gmail.com"; // fallback ako nema email
            await _emailSender.SendEmailAsync(toEmail, subject, body);
        }
    }
}
