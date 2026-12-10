using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;

namespace Inventario.Api.Tests;

public sealed class InventarioApiFixture : IAsyncLifetime
{
    private const string DefaultServerConnection =
        @"Server=localhost\SQLEXPRESS;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=True";

    private readonly string _databaseName = $"InventarioHibrido_Test_{Guid.NewGuid():N}";
    private readonly string _masterConnectionString;

    public InventarioApiFixture()
    {
        var serverConnection = Environment.GetEnvironmentVariable("INVENTARIO_TEST_SQLSERVER")
            ?? DefaultServerConnection;

        _masterConnectionString = new SqlConnectionStringBuilder(serverConnection)
        {
            InitialCatalog = "master"
        }.ConnectionString;

        var connectionString = new SqlConnectionStringBuilder(serverConnection)
        {
            InitialCatalog = _databaseName
        }.ConnectionString;

        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", connectionString);
        Environment.SetEnvironmentVariable("Jwt__Issuer", "Inventario.Test");
        Environment.SetEnvironmentVariable("Jwt__Audience", "Inventario.Test.Clientes");
        Environment.SetEnvironmentVariable(
            "Jwt__Secret",
            "TEST-ONLY-InventarioHibrido-JWT-Key-2026-0123456789abcdef");
        Environment.SetEnvironmentVariable("Jwt__ExpirationMinutes", "60");
        Environment.SetEnvironmentVariable("Jwt__RefreshTokenDays", "7");
        Environment.SetEnvironmentVariable("Seed__Enabled", "true");
        Environment.SetEnvironmentVariable("Seed__AdminUser", "admin");
        Environment.SetEnvironmentVariable("Seed__AdminPassword", AdminPassword);
        Environment.SetEnvironmentVariable("Seed__AdminNombreCompleto", "Administrador de Pruebas");
        Environment.SetEnvironmentVariable("Logging__LogLevel__Default", "Warning");
        Environment.SetEnvironmentVariable("Logging__LogLevel__Microsoft.AspNetCore", "Warning");
        Environment.SetEnvironmentVariable(
            "Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command",
            "Warning");

        Factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
    }

    public const string AdminPassword = "Admin#Test2026!X";

    public WebApplicationFactory<Program> Factory { get; }

    public HttpClient CreateClient() => Factory.CreateClient();

    public async Task InitializeAsync()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync("/health");
        response.EnsureSuccessStatusCode();
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        SqlConnection.ClearAllPools();

        try
        {
            await using var connection = new SqlConnection(_masterConnectionString);
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();
            command.CommandText = $"""
                IF DB_ID(N'{_databaseName}') IS NOT NULL
                BEGIN
                    ALTER DATABASE [{_databaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                    DROP DATABASE [{_databaseName}];
                END
                """;

            await command.ExecuteNonQueryAsync();
        }
        catch (SqlException exception)
        {
            Console.Error.WriteLine(
                $"No se pudo eliminar la base de pruebas '{_databaseName}': {exception.Message}");
        }
    }
}
