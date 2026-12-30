using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace BuildingBlocks.Observability;

public sealed class SqlApplicationExceptionLogWriter(IConfiguration configuration) : IApplicationExceptionLogWriter
{
    public async Task WriteAsync(ApplicationExceptionLog entry, CancellationToken cancellationToken)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is missing.");
        await using var connection = new SqlConnection(connectionString);
        await connection.ExecuteAsync(new CommandDefinition(
            "dbo.AppLogs_Write",
            new
            {
                entry.ServiceName,
                entry.ExceptionType,
                entry.Message,
                entry.StackTrace,
                entry.RequestPath,
                entry.TraceId
            },
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken));
    }
}
