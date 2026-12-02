using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Artemis.Application.Constants;
using Artemis.Application.DTOs.Authentication;
using Artemis.Application.Enums;
using Artemis.Application.Interface.Authentication;
using Artemis.Application.Services.Authentication;
using Artemis.Infrastructure.Options;
using Microsoft.IdentityModel.Tokens;

namespace Artemis.Infrastructure.Services.Authentication;

public class JwtTokenService(JwtOptions options, TimeProvider clock) : IApiTokenService
{
    public ApiTokenDto CreateToken(TokenSubjectDto subject, string sessionVersion)
    {
        ArgumentNullException.ThrowIfNull(subject);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject.UserId);
        ArgumentException.ThrowIfNullOrWhiteSpace(subject.UserName);
        ArgumentException.ThrowIfNullOrWhiteSpace(sessionVersion);
        if (!LoginEligibility.CanLogin(true, subject.Role, LoginChannel.Api))
        {
            throw new ArgumentException("Role is not allowed to receive an API token.", nameof(subject));
        }

        var identity = TokenClaims.Create(subject);
        // Validate identity mapping before issuing a signed token.
        if (identity.Count != 3
            || identity.GetValueOrDefault(TokenClaimNames.Subject) != subject.UserId
            || identity.GetValueOrDefault(TokenClaimNames.UserName) != subject.UserName
            || identity.GetValueOrDefault(TokenClaimNames.Role) != subject.Role)
        {
            throw new InvalidOperationException("Token identity claims do not match their subject.");
        }

        var issuedAt = DateTimeOffset.FromUnixTimeSeconds(clock.GetUtcNow().ToUnixTimeSeconds());
        var expiresAt = issuedAt.AddMinutes(options.LifetimeMinutes);
        var claims = identity.Select(pair => new Claim(pair.Key, pair.Value)).ToList();
        claims.Add(new Claim(TokenClaimNames.IssuedAt,
            issuedAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture),
            ClaimValueTypes.Integer64));
        claims.Add(new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")));
        claims.Add(new Claim(TokenClaimNames.SessionVersion, sessionVersion));

        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims: claims,
            notBefore: issuedAt.UtcDateTime,
            expires: expiresAt.UtcDateTime,
            signingCredentials: new SigningCredentials(
                new SymmetricSecurityKey(options.GetSigningKeyBytes()),
                SecurityAlgorithms.HmacSha256));
        return new ApiTokenDto(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
