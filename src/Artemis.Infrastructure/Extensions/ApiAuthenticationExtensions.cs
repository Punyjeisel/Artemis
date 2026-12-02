using System.Globalization;
using Artemis.Application.Constants;
using Artemis.Application.DTOs.Authentication;
using Artemis.Application.Enums;
using Artemis.Application.Interface.Authentication;
using Artemis.Application.Services.Authentication;
using Artemis.Infrastructure.Options;
using Artemis.Infrastructure.Services.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.IdentityModel.Tokens;

namespace Artemis.Infrastructure.Extensions;

public static class ApiAuthenticationExtensions
{
    public static IServiceCollection AddApiAuthentication(
        this IServiceCollection services, IConfiguration configuration)
    {
        var jwt = configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
        var key = new SymmetricSecurityKey(jwt.GetSigningKeyBytes());
        services.AddSingleton(jwt);
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IApiTokenService, JwtTokenService>();
        services.AddScoped<IApiAuthenticationService, IdentityApiAuthenticationService>();
        services.AddScoped<IApiTokenSessionValidator, IdentityApiTokenSessionValidator>();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,
                    RequireSignedTokens = true,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.Zero,
                    NameClaimType = TokenClaimNames.UserName,
                    RoleClaimType = TokenClaimNames.Role
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var principal = context.Principal;
                        var userId = principal?.FindFirst(TokenClaimNames.Subject)?.Value;
                        var userName = principal?.FindFirst(TokenClaimNames.UserName)?.Value;
                        var role = principal?.FindFirst(TokenClaimNames.Role)?.Value;
                        var version = principal?.FindFirst(TokenClaimNames.SessionVersion)?.Value;
                        var issuedClaim = principal?.FindFirst(TokenClaimNames.IssuedAt)?.Value;
                        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(userName)
                            || string.IsNullOrWhiteSpace(role) || string.IsNullOrWhiteSpace(version)
                            || !LoginEligibility.CanLogin(true, role, LoginChannel.Api)
                            || !long.TryParse(issuedClaim, NumberStyles.Integer,
                                CultureInfo.InvariantCulture, out var issuedSeconds))
                        {
                            context.Fail("Required token identity claims are missing or invalid.");
                            return;
                        }

                        try
                        {
                            var issuedAt = DateTimeOffset.FromUnixTimeSeconds(issuedSeconds);
                            var expiresAt = new DateTimeOffset(context.SecurityToken.ValidTo);
                            var now = context.HttpContext.RequestServices
                                .GetRequiredService<TimeProvider>().GetUtcNow();
                            if (!TokenLifetime.IsValid(issuedAt, expiresAt, now))
                            {
                                context.Fail("Token issuance or expiration is invalid.");
                                return;
                            }
                        }
                        catch (ArgumentOutOfRangeException)
                        {
                            context.Fail("Token timestamps are outside the supported range.");
                            return;
                        }
                        var validator = context.HttpContext.RequestServices
                            .GetRequiredService<IApiTokenSessionValidator>();
                        if (!await validator.IsCurrentAsync(
                                new TokenSubjectDto(userId, userName, role), version))
                        {
                            context.Fail("Token session is no longer current.");
                        }
                    }
                };
            });
        services.AddAuthorization(options =>
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build());
        return services;
    }
}
