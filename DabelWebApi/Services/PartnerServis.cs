using System.Data;
using DabelWebApi.Core.DTO.NoviModeli;
using DabelWebApi.Core.Repositories;
using Dapper;
using Ghostscript.NET.PDFA3Converter.ZUGFeRD;
using Microsoft.Data.SqlClient;

namespace DabelWebApi.Services
{
    public interface IPartnerServis
    {
        public Task<List<string>> DajAsortiman(string partnerId = "", string lokacija="");
    }
    public class PartnerServis : IPartnerServis
    {
        private readonly IConfiguration _configuration;
        public PartnerServis(IConfiguration configuration) {
            _configuration = configuration;

        }
        public async Task<List<string>> DajAsortiman(string partnerId = "", string lokacija="")
        {

            List<string> rezultat = new List<string>();
            string konekcija = _configuration.GetConnectionString("DefaultConnection");
            //ako je partner prosledjen, trazimo artikle za tog partnera
            if (!string.IsNullOrWhiteSpace(partnerId))
            {
                if (!string.IsNullOrWhiteSpace(lokacija))
                {
                    //trazimo artikle za lokaciju i parntera
                    using (SqlConnection conn = new SqlConnection(konekcija))
                    {
                        await conn.OpenAsync();
                        string query = "select distinct Artikal from PartnerAsortiman where Partner = @Partner and Lokacija = @Lokacija";
                        using var cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@Lokacija", lokacija);
                        cmd.Parameters.AddWithValue("@Partner", partnerId);
                        using var reader = await cmd.ExecuteReaderAsync();
                        while (await reader.ReadAsync())
                        {
                            string artikal = reader.GetString(0);
                            rezultat.Add(artikal);
                        }
                        reader.Close();
                    }
                }
                else
                {
                    //ako nije prosledjena lokacija, trazimo artikle samo za partnera
                    using (SqlConnection conn = new SqlConnection(konekcija))
                    {
                        await conn.OpenAsync();

                        string query = "select distinct Artikal from PartnerAsortiman where partner = @Partner";
                        using var cmd = new SqlCommand(query, conn);
                        cmd.Parameters.AddWithValue("@Partner", partnerId);
                        using var reader = await cmd.ExecuteReaderAsync();
                        while (await reader.ReadAsync())
                        {
                            string artikal = reader.GetString(0);
                            rezultat.Add(artikal);
                        }
                        reader.Close();

                    }
                }   
            }
            return rezultat;
        }

    }
}
