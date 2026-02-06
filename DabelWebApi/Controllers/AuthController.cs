using DabelWebApi.Core.DTO;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;
using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace DabelWebApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
            private readonly IConfiguration _configuration;
        public AuthController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GenerateJwtToken(LoginPodaci login)
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var secretKey = jwtSettings.GetValue<string>("SecretKey");
            var issuer = jwtSettings.GetValue<string>("Issuer");
            var audience = jwtSettings.GetValue<string>("Audience");
            var expiryMinutes = jwtSettings.GetValue<int>("ExpiryMinutes");

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, login.KorisnickoIme),
                new Claim("korisnickoIme", login.KorisnickoIme ?? ""),
                new Claim(ClaimTypes.NameIdentifier, login.idKorisnika ?? ""),
                new Claim("email", login.Email ?? ""),
                new Claim("id", login.idKorisnika ?? ""),
                new Claim("webUloga", login.WEBUloga ?? ""),
                new Claim("drzava", login.Drzava ?? ""),
                new Claim("partner", login.Partner ?? ""),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            if (login.FinKarta != null)
            {
                claims.Add(new Claim("idPartnera", login.FinKarta.idPartnera ?? ""));
                claims.Add(new Claim("trenutnoZaduzenje", Convert.ToString(login.FinKarta.TrenutnoZaduzenje)));
                claims.Add(new Claim("raspolozivoStanje", Convert.ToString(login.FinKarta.RaspolozivoStanje)));
                claims.Add(new Claim("dozvoljenoZaduzenje", Convert.ToString(login.FinKarta.DozvoljenoZaduzenje)));
                claims.Add(new Claim("pristigloNaNaplatu", Convert.ToString(login.FinKarta.PristigloNaNaplatu)));
            }
            var token = new JwtSecurityToken(
                issuer,
                audience,
                claims,
                expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        [HttpPost("LoginPodaci")]
        public IActionResult LoginPodaci([FromBody] LoginPodaci dto)
        {
            
            string connString = _configuration.GetConnectionString("DefaultConnection");
            LoginPodaci? login = null;

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                string query = @"SELECT LoginPodaci.KorisnickoIme, LoginPodaci.Lozinka, LoginPodaci.IdKorisnika, LoginPodaci.Partner, WEBUloge.uloga, Partner.Drzava, FinKarta.IdPartnera, FinKarta.TrenutnoZaduzenje, FinKarta.RaspolozivoStanje, FinKarta.DozvoljenoZaduzenje, FinKarta.PristigloNaNaplatu, DozvoleKorisnik.idDozvole, DozvoleKorisnik.Status 
                    FROM LoginPodaci 
                    LEFT JOIN Partner ON LoginPodaci.partner = Partner.IdPartnera
                    LEFT JOIN UlogeKorisnici ON LoginPodaci.IdKorisnika = UlogeKorisnici.idKorisnika
                    LEFT JOIN WEBUloge ON UlogeKorisnici.idUloge = WEBUloge.id 
                    LEFT JOIN FinKarta ON FinKarta.IdPartnera = LoginPodaci.partner
                    LEFT JOIN DozvoleKorisnik ON DozvoleKorisnik.idKorisnika = LoginPodaci.Partner
                    WHERE LoginPodaci.KorisnickoIme = @korisnickoIme";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@KorisnickoIme", dto.KorisnickoIme);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            int statusDozvole = reader.IsDBNull(reader.GetOrdinal("Status"))
                                ? 0
                                : reader.GetInt32(reader.GetOrdinal("Status"));

                            if (statusDozvole == 1)
                            {
                                return BadRequest(new { message = "⛔ Pristup ovom nalogu je onemogućen od strane administratora." });
                            }

                            login = new LoginPodaci();
                            login.KorisnickoIme = reader.IsDBNull(reader.GetOrdinal("KorisnickoIme")) ? "" : reader.GetString(reader.GetOrdinal("KorisnickoIme"));
                            login.Lozinka = reader.IsDBNull(reader.GetOrdinal("Lozinka")) ? "" : reader.GetString(reader.GetOrdinal("Lozinka"));
                            login.idKorisnika = reader.IsDBNull(reader.GetOrdinal("IdKorisnika")) ? "" : reader.GetString(reader.GetOrdinal("IdKorisnika"));
                            login.WEBUloga = reader.IsDBNull(reader.GetOrdinal("uloga")) ? null : reader.GetString(reader.GetOrdinal("uloga"));
                            login.Drzava = reader.IsDBNull(reader.GetOrdinal("Drzava")) ? null : reader.GetString(reader.GetOrdinal("Drzava"));
                            login.Partner = reader.IsDBNull(reader.GetOrdinal("Partner")) ? "" : reader.GetString(reader.GetOrdinal("Partner"));
                            login.FinKarta = new FinKartaDTO();
                            login.FinKarta.idPartnera = reader.IsDBNull(reader.GetOrdinal("idPartnera")) ? null : reader.GetString(reader.GetOrdinal("idPartnera"));
                            login.FinKarta.TrenutnoZaduzenje = reader.IsDBNull(reader.GetOrdinal("TrenutnoZaduzenje")) ? 0:  reader.GetDouble(reader.GetOrdinal("TrenutnoZaduzenje"));
                            login.FinKarta.RaspolozivoStanje = reader.IsDBNull(reader.GetOrdinal("RaspolozivoStanje")) ? 0 : reader.GetDouble(reader.GetOrdinal("RaspolozivoStanje"));
                            login.FinKarta.DozvoljenoZaduzenje = reader.IsDBNull(reader.GetOrdinal("DozvoljenoZaduzenje")) ? 0 : reader.GetDouble(reader.GetOrdinal("DozvoljenoZaduzenje"));
                            login.FinKarta.PristigloNaNaplatu = reader.IsDBNull(reader.GetOrdinal("PristigloNaNaplatu")) ? 0 : reader.GetDouble(reader.GetOrdinal("PristigloNaNaplatu"));


                        }
                    }
                }
            }

            if (login == null)
            {
                return NotFound(new {message = "❌ Korisnik nije pronađen ❌" });
            }

            if (login.Lozinka != dto.Lozinka)
            {
                return Unauthorized(new {message = "❌ Lozinka nije ispravna ❌" });
            }

            var token = GenerateJwtToken(login);

            return Ok(new { token = token });
            //return Ok(login);
        }

        // Omogući preflight OPTIONS zahtev
        [HttpOptions("LoginPodaci")]
        public IActionResult Options() => Ok();

    }
}
