using System.Data;
using Microsoft.Data.SqlClient;

namespace DabelApi.Data;

public class WebContext
{
    private readonly string _connectionString;

    public WebContext(IConfiguration config)
    {
        _connectionString = config.GetConnectionString("DefaultConnection")!;
    }

    public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
}