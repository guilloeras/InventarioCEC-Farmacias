using System.Data.Common;
using Microsoft.Data.SqlClient;

namespace Inventario.Api.Data;

public sealed class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(IConfiguration configuration)
    {
        var configured = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(configured))
        {
            throw new InvalidOperationException("Falta la cadena de conexión 'DefaultConnection'.");
        }

        var builder = new SqlConnectionStringBuilder(configured)
        {
            ApplicationName = "Inventario.Api.Reportes",
            ConnectTimeout = 15,
            MultipleActiveResultSets = false
        };

        _connectionString = builder.ConnectionString;
    }

    public async Task<DbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
