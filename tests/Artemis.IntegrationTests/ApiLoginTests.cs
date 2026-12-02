using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Artemis.Application.Constants;
using Artemis.Application.Enums;
using Artemis.Application.Interface.Authentication;
using Artemis.Infrastructure.Identity;
using Artemis.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Artemis.IntegrationTests;

[Trait("Category", "SqlServer")]
public class ApiLoginTests(IdentityWebFixture database)
    : IClassFixture<IdentityWebFixture>, IAsyncLifetime
{
    private WebApplicationFactory<Api.Program> factory = null!;

    public Task InitializeAsync()
    {
        using var scope = database.Factory.Services.CreateScope();
        var connection = scope.ServiceProvider.GetRequiredService<ArtemisDbContext>()
            .Database.GetConnectionString();
        var key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        factory = new WebApplicationFactory<Api.Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Development");
            builder.UseSetting("ConnectionStrings:DefaultConnection", connection);
            builder.UseSetting("Jwt:Issuer", JwtApiFixture.Issuer);
            builder.UseSetting("Jwt:Audience", JwtApiFixture.Audience);
            builder.UseSetting("Jwt:SigningKey", key);
            builder.ConfigureServices(services => services.AddControllers()
                .AddApplicationPart(typeof(JwtProbeController).Assembly));
        });
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        if (factory is not null) await factory.DisposeAsync();
    }

    [Theory]
    [InlineData("admin-api", "admin", Roles.Administrador)]
    [InlineData("comercio", "commerce", Roles.Comercio)]
    public async Task Login_returns_a_consumable_jwt_for_the_real_user(
        string userName, string probe, string expectedRole)
    {
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/account/login",
            new { userName, password = database.Password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore == true);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.NotNull(body);
        Assert.Single(body);
        Assert.True(body.TryGetValue("jwt", out var jwt));
        var token = new JwtSecurityTokenHandler().ReadJwtToken(jwt);
        Assert.Equal(userName, token.Claims.Single(c => c.Type == TokenClaimNames.UserName).Value);
        Assert.Equal(expectedRole, token.Claims.Single(c => c.Type == TokenClaimNames.Role).Value);
        Assert.True(token.Payload.ContainsKey(TokenClaimNames.IssuedAt));
        Assert.True(token.Payload.ContainsKey("exp"));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", jwt);
        using var secured = await client.GetAsync($"/__tests/jwt/{probe}");
        Assert.Equal(HttpStatusCode.OK, secured.StatusCode);
    }

    [Theory]
    [InlineData("missing-user", false, HttpStatusCode.Unauthorized)]
    [InlineData("admin-api", false, HttpStatusCode.Unauthorized)]
    [InlineData("inactivo", true, HttpStatusCode.Unauthorized)]
    [InlineData("cliente", true, HttpStatusCode.Forbidden)]
    [InlineData("cajero", true, HttpStatusCode.Forbidden)]
    public async Task Login_rejects_credentials_state_or_role(
        string userName, bool useValidPassword, HttpStatusCode expected)
    {
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/account/login", new
        {
            userName,
            password = useValidPassword ? database.Password : "Incorrect-credential-1!"
        });
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, System.Text.Json.JsonElement>>();
        Assert.NotNull(body);
        Assert.False(body.ContainsKey("jwt"));
    }

    [Theory]
    [InlineData("", "nonempty")]
    [InlineData("admin-api", "")]
    [InlineData("   ", "nonempty")]
    public async Task Missing_fields_return_validation_problem_before_authentication(
        string userName, string password)
    {
        using var client = CreateClient();
        using var response = await client.PostAsJsonAsync("/account/login", new { userName, password });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Inactivating_a_user_rejects_an_already_issued_token()
    {
        using var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await IssueTokenAsync("admin-api"));
        using var before = await client.GetAsync("/__tests/jwt/admin");
        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByNameAsync("admin-api");
        Assert.NotNull(user);
        user.IsActive = false;
        Assert.True((await users.UpdateAsync(user)).Succeeded);
        try
        {
            using var after = await client.GetAsync("/__tests/jwt/admin");
            Assert.Equal(HttpStatusCode.Unauthorized, after.StatusCode);
        }
        finally
        {
            user.IsActive = true;
            Assert.True((await users.UpdateAsync(user)).Succeeded);
        }
    }

    [Fact]
    public async Task Changing_the_security_stamp_revokes_existing_tokens()
    {
        using var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await IssueTokenAsync("admin-api"));
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByNameAsync("admin-api");
        Assert.NotNull(user);
        Assert.True((await users.UpdateSecurityStampAsync(user)).Succeeded);
        using var response = await client.GetAsync("/__tests/jwt/admin");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Changing_roles_revokes_the_token_instead_of_trusting_old_claims()
    {
        using var client = CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await IssueTokenAsync("admin-api"));
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByNameAsync("admin-api");
        Assert.NotNull(user);
        Assert.True((await users.RemoveFromRoleAsync(user, Roles.Administrador)).Succeeded);
        Assert.True((await users.AddToRoleAsync(user, Roles.Comercio)).Succeeded);
        try
        {
            using var response = await client.GetAsync("/__tests/jwt/admin");
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
        finally
        {
            Assert.True((await users.RemoveFromRoleAsync(user, Roles.Comercio)).Succeeded);
            Assert.True((await users.AddToRoleAsync(user, Roles.Administrador)).Succeeded);
        }
    }

    private HttpClient CreateClient() => factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    });

    private async Task<string> IssueTokenAsync(string userName)
    {
        // Exercise backend issuance independently from the pending HTTP-mapping exercise.
        await using var scope = factory.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<IApiAuthenticationService>();
        var result = await service.LoginAsync(userName, database.Password);
        Assert.Equal(ApiLoginStatus.Success, result.Status);
        Assert.NotNull(result.Token);
        return result.Token.AccessToken;
    }
}
