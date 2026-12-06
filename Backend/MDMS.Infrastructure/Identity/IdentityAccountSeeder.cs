
using MDMS.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Identity;

public static class IdentityAccountSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager)
    {
        // Create the three application roles if they don't exist.
        string[] roles =
        {
            "Customer",
            "ZoneAdmin",
            "EnterpriseAdmin"
        };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var roleResult = await roleManager.CreateAsync(
                    new IdentityRole<Guid>(role));

                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create role {role}: " +
                        string.Join(", ", roleResult.Errors.Select(e => e.Description)));
                }
            }
        }

        // Load existing Phase 1 domain users.
        var domainUsers = await context.DomainUsers
            .AsNoTracking()
            .ToListAsync();

        foreach (var domainUser in domainUsers)
        {
            var identityUser = await userManager.Users
                .FirstOrDefaultAsync(u => u.DomainUserId == domainUser.Id);

            if (identityUser == null)
            {
                // Prevent linking an existing email to the wrong domain user.
                var emailOwner = await userManager.FindByEmailAsync(domainUser.Email);

                if (emailOwner != null)
                {
                    throw new InvalidOperationException(
                        $"Email {domainUser.Email} is already linked to another Identity account.");
                }

                identityUser = new ApplicationUser
                {
                    DomainUserId = domainUser.Id,
                    UserName = domainUser.Email,
                    Email = domainUser.Email,
                    PhoneNumber = domainUser.Phone,
                    EmailConfirmed = false
                };

                // Create without a password. Password setup comes later.
                var createResult = await userManager.CreateAsync(identityUser);

                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not create account for {domainUser.Email}: " +
                        string.Join(", ", createResult.Errors.Select(e => e.Description)));
                }
            }

            var expectedRole = domainUser.Role.ToString();

            if (!await userManager.IsInRoleAsync(identityUser, expectedRole))
            {
                var roleResult = await userManager.AddToRoleAsync(
                    identityUser, expectedRole);

                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Could not assign {expectedRole} to {domainUser.Email}: " +
                        string.Join(", ", roleResult.Errors.Select(e => e.Description)));
                }
            }
        }
    }
}
