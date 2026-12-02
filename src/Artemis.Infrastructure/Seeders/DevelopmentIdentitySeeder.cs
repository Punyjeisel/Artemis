using Artemis.Application.Constants;
using Artemis.Infrastructure.Identity;
using Artemis.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;

namespace Artemis.Infrastructure.Seeders;

public class DevelopmentIdentitySeeder(
    ArtemisDbContext context,
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole> roles,
    IHostEnvironment environment)
{
    public async Task SeedAsync(string password)
    {
        if (!environment.IsDevelopment())
        {
            throw new InvalidOperationException("Identity demo seeding is restricted to Development.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        await using var transaction = await context.Database.BeginTransactionAsync();
        foreach (var role in new[] { Roles.Administrador, Roles.Cajero, Roles.Cliente, Roles.Comercio })
        {
            if (!await roles.RoleExistsAsync(role))
            {
                EnsureSucceeded(await roles.CreateAsync(new IdentityRole(role)));
            }
        }

        var accounts = new[]
        {
            (UserName: "admin", Role: Roles.Administrador),
            (UserName: "cajero", Role: Roles.Cajero),
            (UserName: "cliente", Role: Roles.Cliente),
            (UserName: "admin-api", Role: Roles.Administrador),
            (UserName: "comercio", Role: Roles.Comercio)
        };
        foreach (var account in accounts)
        {
            var email = $"{account.UserName}@artemis.example.test";
            var existing = await users.FindByNameAsync(account.UserName);
            if (existing is not null)
            {
                // Never reset passwords, reactivate users or elevate existing accounts.
                if (existing.Email != email || !await users.IsInRoleAsync(existing, account.Role))
                {
                    throw new InvalidOperationException(
                        $"Existing account '{account.UserName}' conflicts with demo seeding.");
                }
                continue;
            }

            var user = new ApplicationUser
            {
                UserName = account.UserName,
                Email = email,
                EmailConfirmed = true,
                IsActive = true
            };
            EnsureSucceeded(await users.CreateAsync(user, password));
            EnsureSucceeded(await users.AddToRoleAsync(user, account.Role));
        }
        await transaction.CommitAsync();
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                string.Join("; ", result.Errors.Select(error => error.Description)));
        }
    }
}
