using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Security.Authentication.ExtendedProtection;
using System.Threading.Tasks;
using DabelWebApi.Core.DTO;
using DocumentFormat.OpenXml.Office2010.ExcelAc;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Primitives;

namespace DabelWebApi.Services
{
    public interface ICeneServis
    {
        public Task<List<Cena>> DajCenuAsync(string idPartnera, List<string> artikalLista);
        public Task<List<Cena>> DajNaAkcijiAsync(string idPartnera, List<string> artikalLista);
        
    }
    public class CeneServis : ICeneServis
    {
        private readonly IConfiguration _configuration;
        public CeneServis(IConfiguration configuration)
        {
            _configuration = configuration;
        }
        public async Task<List<Cena>> DajCenuAsync(string idPartnera, List<string> artikalLista)
        {
            List<Cena> cene = new List<Cena>();
            string drzava = (string)await DajStringIzTabelePoVrPolja("Partner", "Drzava", $"idPartnera = '{idPartnera}'");
            string valuta = (string)await DajStringIzTabelePoVrPolja("Valute", "valuta", $"zemlja = '{drzava}'");
            List<CenaKolicina> osnovneCene = await DajOsnovnuCenu(drzava, artikalLista);
            foreach (var osnovnaCena in osnovneCene)
            {
                Cena cena = new Cena();
                cena.idArtikla = osnovnaCena.idArtikla;
                cena.OsnovnaCena = osnovnaCena.Cena;
                cene.Add(cena);
            }
            int idCenAkcija = await DajCenovnikPoDrzaviIPrioritetu(drzava, 2);
            List<CenaKolicina> akcijeDrzava = await DajCeneIKolicinePoCenovniku(idCenAkcija);
            foreach (var ad in akcijeDrzava)
            {
                foreach(var cena in cene)
                {
                    if(ad.idArtikla == cena.idArtikla)
                    {
                        cena.AkcijskaCena = ad.Cena;
                        cena.Kolicina = ad.Kolicina;
                    }
                }
            }
            int idAkcijaPartner = await DajCenovnikPoPartneru(idPartnera);

            List<CenaKolicina> akcijePartner = await DajCeneIKolicinePoCenovniku(idAkcijaPartner);
            foreach (var ad in akcijePartner)
            {
                foreach (var cena in cene)
                {
                    if (ad.idArtikla == cena.idArtikla)
                    {
                        cena.AkcijskaCena = ad.Cena;
                        cena.Kolicina = ad.Kolicina;
                    }
                }
            }
            return cene;
        }

        public async Task<List<CenaKolicina>> DajOsnovnuCenu(string drzava, List<string> artikalLista)
        {
            int idOsnCenovnik = await DajCenovnikPoDrzaviIPrioritetu(drzava, 3);

            List<CenaKolicina> cenovnik = await DajCeneIKolicinePoCenovniku(idOsnCenovnik);
            List<CenaKolicina> cenovnikZaArtikalListu = new List<CenaKolicina>();
            foreach(var cena in cenovnik)
            {
                foreach(string artikal in artikalLista)
                {
                    if (cena.idArtikla == artikal)
                    {
                        cenovnikZaArtikalListu.Add(cena);
                    }
                }
            }
            return cenovnikZaArtikalListu;

        }
        
        public async Task<List<CenaKolicina>> DajCeneIKolicinePoCenovniku(int idCenovnika)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            List<CenaKolicina> ceneZaArtikalListu = new List<CenaKolicina>();
            using (var conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string upitCene = @"select IdArtikla,Cena,Kolicina from ArtikalCenaNovo where idCenovnika= @idCenovnika";
                //dohvatamo cenovnik po kriterijumu
                //Dictionary<string, double> stavkeCenovnika = new Dictionary<string, double>();
                using (var cmd = new SqlCommand(upitCene, conn))
                {
                    cmd.Parameters.AddWithValue("@idCenovnika", idCenovnika);
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            CenaKolicina ck = new CenaKolicina();
                            ck.idArtikla = reader.GetString(0);
                            ck.Cena= reader.GetDouble(1);
                            ck.Kolicina = reader.GetDouble(2);
                            //nastavi sa cena kolicina akcija
                            ceneZaArtikalListu.Add(ck);
                        }
                    }
                }
            }
            return ceneZaArtikalListu;
        }
        public async Task<int> DajCenovnikPoPartneru(string partner)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            List<KeyValuePair<string, double>> ceneZaArtikalListu = new List<KeyValuePair<string, double>>();
            int idCenovnika = 0;
            using (var conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string upitCenovnik = @"select ID from NovCenovnik where Partner = @Partner";
                //dohvatamo cenovnik po kriterijumu
                using (var cmd = new SqlCommand(upitCenovnik, conn))
                {
                    cmd.Parameters.AddWithValue("@Partner", partner);
                    object? o = new object();
                    o = await cmd.ExecuteScalarAsync();
                    if (o == null)
                    {
                        idCenovnika = 0;
                    }
                    else
                    {
                        idCenovnika = (int)o;
                    }


                }
            }
            return idCenovnika;
        }
        public async Task<int> DajCenovnikPoDrzaviIPrioritetu(string drzava, int prioritet)
        {
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            List<KeyValuePair<string, double>> ceneZaArtikalListu = new List<KeyValuePair<string, double>>();
            int idCenovnika = 0;
            using (var conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string upitCenovnik = @"select ID from NovCenovnik where Drzava = @Drzava and Prioritet = @Prioritet";
                //dohvatamo cenovnik po kriterijumu
                Dictionary<string, double> stavkeCenovnika = new Dictionary<string, double>();
                using (var cmd = new SqlCommand(upitCenovnik, conn))
                {
                    cmd.Parameters.AddWithValue("@Drzava", drzava);
                    cmd.Parameters.AddWithValue("@Prioritet", prioritet);
                    object? o = new object();
                    o = await cmd.ExecuteScalarAsync();
                    if(o == null)
                    {
                        idCenovnika = 0;
                    }
                    else
                    {
                        idCenovnika = (int)o;
                    }
                }
            }
            return idCenovnika;
        }
        public async Task<object> DajStringIzTabelePoVrPolja(string tabela, string polje, string uslov = "")
        {
            if (uslov.Length > 0) { uslov = $" where " + uslov; }
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            object vrednost = new object();
            using (var conn = new SqlConnection(konekcija))
            {
                conn.Open();
                string upit = $"select {polje} from {tabela} {uslov}";
                using (var cmd = new SqlCommand(upit, conn))
                {
                    vrednost = await cmd.ExecuteScalarAsync();
                    if (vrednost == null) { throw new Exception("Ne postoji vrednost"); }
                }
            }
            return vrednost;
        }

        public async Task<List<Cena>> DajNaAkcijiAsync(string idPartnera, List<string> artikalLista)
        {
            List<Cena> cene = await DajCenuAsync(idPartnera, artikalLista);
            List<Cena> akcijskeCene = new List<Cena>();
            foreach(var cena in cene)
            {
                if(cena.AkcijskaCena != 0)
                {
                    akcijskeCene.Add(cena);
                }
            }
            return akcijskeCene;
        }
    }
}
