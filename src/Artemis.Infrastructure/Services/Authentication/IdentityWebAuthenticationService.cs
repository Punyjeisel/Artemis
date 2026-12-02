using Artemis.Application.DTOs.Authentication;
using Artemis.Application.Enums;
using Artemis.Application.Interface.Authentication;
using Artemis.Application.Services.Authentication;
using Artemis.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace Artemis.Infrastructure.Services.Authentication;

public class IdentityWebAuthenticationService(
    UserManager<ApplicationUser> users,
    SignInManager<ApplicationUser> signIn) : IWebAuthenticationService
{
    public async Task<WebLoginResult> SignInAsync(string userName, string password)
    {
        var user = await users.FindByNameAsync(userName);
        if (user is null)
        {
            return new(WebLoginStatus.InvalidCredentials);
        }

        if (await users.IsLockedOutAsync(user))
        {
            return new(WebLoginStatus.LockedOut);
        }

        // Check credentials before revealing account status or channel restrictions.
        if (!await users.CheckPasswordAsync(user, password))
        {
            await users.AccessFailedAsync(user);
            return new(WebLoginStatus.InvalidCredentials);
        }

        if (!user.IsActive || !user.EmailConfirmed)
        {
            return new(WebLoginStatus.Inactive);
        }

        var roles = await users.GetRolesAsync(user);
        if (roles.Count != 1
            || !LoginEligibility.CanLogin(user.IsActive, roles[0], LoginChannel.WebApp))
        {
            return new(WebLoginStatus.ChannelNotAllowed);
        }

        // Identity repeats its own lockout/confirmation checks before issuing a cookie.
        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            return new(result.IsLockedOut
                ? WebLoginStatus.LockedOut
                : WebLoginStatus.InvalidCredentials);
        }

        await signIn.SignInAsync(user, isPersistent: false);
        return new(WebLoginStatus.Success, roles[0]);
    }

    public Task SignOutAsync() => signIn.SignOutAsync();
}
