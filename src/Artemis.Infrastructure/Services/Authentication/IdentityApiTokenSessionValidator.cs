using Artemis.Application.DTOs.Authentication;
using Artemis.Application.Enums;
using Artemis.Application.Interface.Authentication;
using Artemis.Application.Services.Authentication;
using Artemis.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace Artemis.Infrastructure.Services.Authentication;

public class IdentityApiTokenSessionValidator(UserManager<ApplicationUser> users)
    : IApiTokenSessionValidator
{
    public async Task<bool> IsCurrentAsync(TokenSubjectDto subject, string version)
    {
        var user = await users.FindByIdAsync(subject.UserId);
        if (user is null || !user.IsActive || !user.EmailConfirmed
            || user.UserName != subject.UserName || string.IsNullOrWhiteSpace(user.SecurityStamp)
            || await users.IsLockedOutAsync(user))
        {
            return false;
        }

        var roles = await users.GetRolesAsync(user);
        return roles.Count == 1 && roles[0] == subject.Role
            && LoginEligibility.CanLogin(user.IsActive, subject.Role, LoginChannel.Api)
            && TokenSessionVersion.FromSecurityStamp(user.SecurityStamp) == version;
    }
}
