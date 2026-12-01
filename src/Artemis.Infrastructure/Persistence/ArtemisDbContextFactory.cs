using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace Artemis.Infrastructure.Persistence;

public class ArtemisDbContextFactory : IDesignTimeDbContextFactory<ArtemisDbContext>
{
    public ArtemisDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets("ArtemisBankingPro-Development")
            .AddEnvironmentVariables()
            .Build();
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Configure ConnectionStrings:DefaultConnection before running EF tools.");
        }

        var options = new DbContextOptionsBuilder<ArtemisDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new ArtemisDbContext(options);
    }
}
