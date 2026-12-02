using Microsoft.AspNetCore.Identity;

// Preserve the CLR namespace recorded in the existing EF migration snapshots.
namespace Artemis.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public bool IsActive { get; set; }
}
