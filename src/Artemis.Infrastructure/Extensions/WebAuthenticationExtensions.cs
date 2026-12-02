using Artemis.Application.Enums;
using Artemis.Application.Interface.Authentication;
using Artemis.Application.Services.Authentication;
using Artemis.Infrastructure.Identity;
using Artemis.Infrastructure.Services.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace Artemis.Infrastructure.Extensions;

public static class WebAuthenticationExtensions
{
    public static IServiceCollection AddWebAuthentication(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.AddScoped<SignInManager<ApplicationUser>>();
        services.AddScoped<IWebAuthenticationService, IdentityWebAuthenticationService>();
        services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
                options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
                options.DefaultSignInScheme = IdentityConstants.ApplicationScheme;
            })
            .AddIdentityCookies();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.Cookie.Name = "Artemis.WebApp";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            options.SlidingExpiration = true;
            options.Events.OnValidatePrincipal = async context =>
            {
                var manager = context.HttpContext.RequestServices
                    .GetRequiredService<SignInManager<ApplicationUser>>();
                var user = await manager.ValidateSecurityStampAsync(context.Principal);
                var roles = user is null
                    ? []
                    : await manager.UserManager.GetRolesAsync(user);
                if (user is null || !user.EmailConfirmed || roles.Count != 1
                    || !LoginEligibility.CanLogin(user.IsActive, roles[0], LoginChannel.WebApp))
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
                    return;
                }

                // Refresh roles per request so deactivation or role changes apply immediately.
                context.ReplacePrincipal(await manager.CreateUserPrincipalAsync(user));
            };
        });
        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });
        return services;
    }
}
