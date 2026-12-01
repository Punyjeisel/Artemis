using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace Artemis.IntegrationTests;

public class StartupTests
{
    [Fact]
    public async Task Api_health_endpoint_returns_healthy()
    {
        await using var factory = new WebApplicationFactory<Api.Program>()
            .WithWebHostBuilder(builder => builder.UseSetting(
                "ConnectionStrings:DefaultConnection",
                "Server=unused;Database=StartupTests;Integrated Security=True;"));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health");

        response.EnsureSuccessStatusCode();
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task WebApp_home_renders_project_name()
    {
        await using var factory = new WebApplicationFactory<WebApp.Program>()
            .WithWebHostBuilder(builder => builder.UseSetting(
                "ConnectionStrings:DefaultConnection",
                "Server=unused;Database=StartupTests;Integrated Security=True;"));
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/");

        response.EnsureSuccessStatusCode();
        Assert.Contains("Artemis Banking Pro", await response.Content.ReadAsStringAsync());
    }
}
