using Artemis.Application.DTOs.Authentication;
using Artemis.Application.Enums;
using Artemis.Application.Interface.Authentication;
using Artemis.Application.Services.Authentication;
using Artemis.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace Artemis.Infrastructure.Services.Authentication;

public class IdentityApiAuthenticationService(
    UserManager<ApplicationUser> users,
    IApiTokenService tokens) : IApiAuthenticationService
{
    public async Task<ApiLoginResultDto> LoginAsync(string userName, string password)
    {
        var user = await users.FindByNameAsync(userName);
        if (user is null) return new(ApiLoginStatus.InvalidCredentials);
        if (await users.IsLockedOutAsync(user)) return new(ApiLoginStatus.LockedOut);
        if (!await users.CheckPasswordAsync(user, password))
        {
            await users.AccessFailedAsync(user);
            return new(ApiLoginStatus.InvalidCredentials);
        }
        if (!user.IsActive || !user.EmailConfirmed) return new(ApiLoginStatus.Inactive);

        var roles = await users.GetRolesAsync(user);
        if (roles.Count != 1
            || !LoginEligibility.CanLogin(user.IsActive, roles[0], LoginChannel.Api))
        {
            return new(ApiLoginStatus.ChannelNotAllowed);
        }
        // Do not silently bypass a future second-factor requirement.
        if (await users.GetTwoFactorEnabledAsync(user)) return new(ApiLoginStatus.InvalidCredentials);
        if (!(await users.ResetAccessFailedCountAsync(user)).Succeeded)
        {
            return new(ApiLoginStatus.InvalidCredentials);
        }

        var subject = new TokenSubjectDto(user.Id, user.UserName!, roles[0]);
        var version = TokenSessionVersion.FromSecurityStamp(user.SecurityStamp);
        return new(ApiLoginStatus.Success, tokens.CreateToken(subject, version));
    }
}
