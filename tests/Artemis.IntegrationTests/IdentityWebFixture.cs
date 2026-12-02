using Artemis.Application.Constants;
using Artemis.Infrastructure.Identity;
using Artemis.Infrastructure.Persistence;
using Artemis.Infrastructure.Seeders;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Artemis.IntegrationTests;

public sealed class IdentityWebFixture : IAsyncLifetime
{
    private readonly string databaseName = $"ArtemisTests_Login_{Guid.NewGuid():N}";
    public string Password { get; } = $"Test-only-Aa1!{Guid.NewGuid():N}";
    public WebApplicationFactory<WebApp.Program> Factory { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets<Api.Program>(optional: true)
            .AddEnvironmentVariables()
            .Build();
        var source = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(source))
        {
            throw new InvalidOperationException(
                "Configure local SQL Server before running login integration tests.");
        }

        var connection = new SqlConnectionStringBuilder(source) { InitialCatalog = databaseName };
        Factory = new WebApplicationFactory<WebApp.Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("ConnectionStrings:DefaultConnection", connection.ConnectionString);
            });
        try
        {
            await using var scope = Factory.Services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<ArtemisDbContext>();
            await context.Database.MigrateAsync();
            await scope.ServiceProvider.GetRequiredService<DevelopmentIdentitySeeder>()
                .SeedAsync(Password);

            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var inactive = new ApplicationUser
            {
                UserName = "inactivo",
                Email = "inactive@artemis.example.test",
                EmailConfirmed = true,
                IsActive = false
            };
            Assert.True((await users.CreateAsync(inactive, Password)).Succeeded);
            Assert.True((await users.AddToRoleAsync(inactive, Roles.Cliente)).Succeeded);
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public HttpClient CreateClient() => Factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    });

    public async Task DisposeAsync()
    {
        if (Factory is null) return;
        try
        {
            await using var scope = Factory.Services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<ArtemisDbContext>();
            // Delete only the GUID-named database owned by this fixture.
            if (context.Database.GetDbConnection().Database != databaseName
                || !databaseName.StartsWith("ArtemisTests_Login_", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Refusing to delete a non-test database.");
            }
            await context.Database.EnsureDeletedAsync();
        }
        finally
        {
            await Factory.DisposeAsync();
        }
    }
}
