using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Artemis.Application.Constants;
using Xunit;

namespace Artemis.IntegrationTests;

public class JwtAuthenticationTests(JwtApiFixture fixture) : IClassFixture<JwtApiFixture>
{
    [Fact]
    public async Task Missing_token_returns_401_without_redirecting_to_mvc()
    {
        using var client = fixture.CreateClient();
        using var response = await client.GetAsync("/__tests/jwt/admin");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Null(response.Headers.Location);
    }

    [Fact]
    public async Task Valid_admin_token_exposes_the_mapped_identity()
    {
        using var client = fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", fixture.CreateToken());
        using var response = await client.GetAsync("/__tests/jwt/admin");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var identity = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.NotNull(identity);
        Assert.Equal("test-user-id", identity["userId"]);
        Assert.Equal("test-user", identity["userName"]);
    }

    [Fact]
    public async Task Commerce_token_receives_403_on_admin_and_200_on_commerce()
    {
        using var client = fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", fixture.CreateToken(Roles.Comercio));
        using var admin = await client.GetAsync("/__tests/jwt/admin");
        Assert.Equal(HttpStatusCode.Forbidden, admin.StatusCode);
        using var commerce = await client.GetAsync("/__tests/jwt/commerce");
        Assert.Equal(HttpStatusCode.OK, commerce.StatusCode);
    }

    [Theory]
    [InlineData("wrong-key")]
    [InlineData("expired")]
    [InlineData("wrong-issuer")]
    [InlineData("wrong-audience")]
    [InlineData("future-issuance")]
    [InlineData("missing-subject")]
    public async Task Invalid_token_returns_401(string defect)
    {
        var token = defect switch
        {
            "wrong-key" => fixture.CreateToken(key: RandomNumberGenerator.GetBytes(32)),
            "expired" => fixture.CreateToken(
                issuedAt: DateTimeOffset.UtcNow.AddMinutes(-20),
                expiresAt: DateTimeOffset.UtcNow.AddMinutes(-1)),
            "wrong-issuer" => fixture.CreateToken(issuer: "Another.Issuer"),
            "wrong-audience" => fixture.CreateToken(audience: "Another.Client"),
            "future-issuance" => fixture.CreateToken(issuedAt: DateTimeOffset.UtcNow.AddMinutes(5)),
            "missing-subject" => fixture.CreateToken(includeSubject: false),
            _ => throw new ArgumentException("Unknown test defect.", nameof(defect))
        };
        using var client = fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await client.GetAsync("/__tests/jwt/admin");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
