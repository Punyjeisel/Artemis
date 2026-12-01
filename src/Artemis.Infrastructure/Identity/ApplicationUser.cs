using Microsoft.AspNetCore.Identity;

namespace Artemis.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public bool IsActive { get; set; }
}
