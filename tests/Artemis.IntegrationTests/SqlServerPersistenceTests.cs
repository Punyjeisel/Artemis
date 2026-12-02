using Artemis.Infrastructure.Extensions;
using Artemis.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Artemis.IntegrationTests;

public class SqlServerPersistenceTests
{
    [Fact]
    [Trait("Category", "SqlServer")]
    public async Task SqlServer_writes_and_reads_a_connection_scoped_temporary_table()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<Api.Program>(optional: true)
            .AddEnvironmentVariables()
            .Build();
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        Assert.False(string.IsNullOrWhiteSpace(connectionString),
            "Configure ConnectionStrings:DefaultConnection with a local development SQL Server.");

        // No application database is created or altered. The temporary table is
        // private to this connection and SQL Server removes it when we disconnect.
        var testConnection = new SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = "master"
        };
        var testConfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = testConnection.ConnectionString
            })
            .Build();
        var services = new ServiceCollection();
        services.AddInfrastructure(testConfiguration);
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<ArtemisDbContext>();

        await context.Database.OpenConnectionAsync();
        try
        {
            await context.Database.ExecuteSqlRawAsync(
                "CREATE TABLE #ArtemisPersistenceProbe ([Value] nvarchar(50) NOT NULL)");
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO #ArtemisPersistenceProbe ([Value]) VALUES ({"Artemis"})");

            var stored = await context.Database
                .SqlQueryRaw<string>("SELECT [Value] FROM #ArtemisPersistenceProbe")
                .SingleAsync();

            Assert.Equal("Artemis", stored);
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }
    }
}
