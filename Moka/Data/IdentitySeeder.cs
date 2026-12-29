
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moka.Models;

namespace Moka.Data;

public static class IdentitySeeder
{
    private const string AdministratorRole = "Administrator";

    public static async Task SeedAsync(
        IServiceProvider services,
        IConfiguration configuration)
    {
        using var scope = services.CreateScope();

        var userManager = scope.ServiceProvider
            .GetRequiredService<UserManager<ApplicationUser>>();

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        // 1. Ensure the Administrator role exists.
        if (!await roleManager.RoleExistsAsync(AdministratorRole))
        {
            var roleResult = await roleManager.CreateAsync(
                new IdentityRole(AdministratorRole));

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Could not create Administrator role: " +
                    string.Join("; ",
                        roleResult.Errors.Select(e => e.Description)));
            }
        }

        // 2. Check whether an administrator already exists.
        var administrators = await userManager.GetUsersInRoleAsync(
            AdministratorRole);

        if (administrators.Count > 0)
        {
            return;
        }

        // 3. Read initial credentials from configuration.
        var email = configuration["BootstrapAdmin:Email"];
        var password = configuration["BootstrapAdmin:Password"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Bootstrap administrator credentials are missing.");
        }

        // 4. Create the initial administrator.
        var admin = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(
            admin, password);

        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                "Could not create initial administrator: " +
                string.Join("; ",
                    createResult.Errors.Select(e => e.Description)));
        }

        // 5. Assign Administrator role.
        var roleAssignment = await userManager.AddToRoleAsync(
            admin, AdministratorRole);

        if (!roleAssignment.Succeeded)
        {
            // Avoid leaving an account without its intended role.
            await userManager.DeleteAsync(admin);

            throw new InvalidOperationException(
                "Could not assign Administrator role: " +
                string.Join("; ",
                    roleAssignment.Errors.Select(e => e.Description)));
        }
    }
}
