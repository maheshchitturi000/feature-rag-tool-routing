using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Ingestion.Infrastructure;

public sealed class SqlConnectionFactory(IConfiguration configuration)
{
    public SqlConnection Create()
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is missing.");
        return new SqlConnection(connectionString);
    }
}
