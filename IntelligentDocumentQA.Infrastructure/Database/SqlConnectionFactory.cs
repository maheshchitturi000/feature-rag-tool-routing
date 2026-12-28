using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
namespace IntelligentDocumentQA.Infrastructure.Database;
public interface IDbConnectionFactory { SqlConnection Create(); }
public sealed class SqlConnectionFactory(IConfiguration configuration) : IDbConnectionFactory
{
    public SqlConnection Create() => new(configuration.GetConnectionString("Default") ?? throw new InvalidOperationException("ConnectionStrings:Default is missing."));
}

