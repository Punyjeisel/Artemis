using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using Artemis.Application.Constants;
using Artemis.Application.DTOs.Authentication;
using Artemis.Application.Interface.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace Artemis.IntegrationTests;

public sealed class JwtApiFixture : IDisposable
{
    public const string Issuer = "Artemis.Tests";
    public const string Audience = "Artemis.Tests.Client";
    public byte[] Key { get; } = RandomNumberGenerator.GetBytes(32);
    public WebApplicationFactory<Api.Program> Factory { get; }

    public JwtApiFixture()
    {
        Factory = new WebApplicationFactory<Api.Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Development");
                builder.UseSetting("ConnectionStrings:DefaultConnection",
                    "Server=unused;Database=JwtTests;Integrated Security=True;");
                builder.UseSetting("Jwt:Issuer", Issuer);
                builder.UseSetting("Jwt:Audience", Audience);
                builder.UseSetting("Jwt:SigningKey", Convert.ToBase64String(Key));
                builder.ConfigureServices(services =>
                {
                    services.AddControllers().AddApplicationPart(typeof(JwtProbeController).Assembly);
                    // Middleware-only tests use a synthetic session, not application SQL data.
                    services.RemoveAll<IApiTokenSessionValidator>();
                    services.AddSingleton<IApiTokenSessionValidator, ProbeSessionValidator>();
                });
            });
    }

    public HttpClient CreateClient() => Factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        BaseAddress = new Uri("https://localhost")
    });

    // Mint independently from TokenClaims so middleware tests do not solve or
    // depend on the student's pending mapping exercise.
    public string CreateToken(
        string role = Roles.Administrador,
        string? issuer = null,
        string? audience = null,
        byte[]? key = null,
        DateTimeOffset? issuedAt = null,
        DateTimeOffset? expiresAt = null,
        bool includeSubject = true)
    {
        var now = DateTimeOffset.UtcNow;
        var claims = new List<Claim>
        {
            new(TokenClaimNames.UserName, "test-user"),
            new(TokenClaimNames.Role, role),
            new(TokenClaimNames.SessionVersion, "probe-version"),
            new(TokenClaimNames.IssuedAt,
                (issuedAt ?? now.AddMinutes(-1)).ToUnixTimeSeconds()
                    .ToString(CultureInfo.InvariantCulture),
                ClaimValueTypes.Integer64)
        };
        if (includeSubject) claims.Add(new Claim(TokenClaimNames.Subject, "test-user-id"));
        var token = new JwtSecurityToken(
            issuer: issuer ?? Issuer,
            audience: audience ?? Audience,
            claims: claims,
            notBefore: now.AddHours(-1).UtcDateTime,
            expires: (expiresAt ?? now.AddMinutes(30)).UtcDateTime,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(key ?? Key), SecurityAlgorithms.HmacSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public void Dispose() => Factory.Dispose();

    private sealed class ProbeSessionValidator : IApiTokenSessionValidator
    {
        public Task<bool> IsCurrentAsync(TokenSubjectDto subject, string version)
            => Task.FromResult(subject.UserId == "test-user-id" && version == "probe-version");
    }
}
