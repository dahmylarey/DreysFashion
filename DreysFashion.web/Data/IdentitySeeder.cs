
using DreysFashion.web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DreysFashion.web.Data
{
    public static class IdentitySeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            var roleManager =
                services.GetRequiredService<RoleManager<IdentityRole>>();

            var userManager =
                services.GetRequiredService<UserManager<ApplicationUser>>();

            var configuration =
                services.GetRequiredService<IConfiguration>();

            const string adminRole = "Admin";

            var adminEmail = configuration["SeedAdmin:Email"]
                ?? "oladeleoluwadamilare@gmail.com";

            var adminPassword = configuration["SeedAdmin:Password"];

            // 1. Ensure the Admin role exists.
            if (!await roleManager.RoleExistsAsync(adminRole))
            {
                var roleResult = await roleManager.CreateAsync(
                    new IdentityRole(adminRole));

                if (!roleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Unable to create Admin role: " +
                        string.Join(", ", roleResult.Errors.Select(e => e.Description)));
                }
            }

            // 2. Find the configured Admin account.
            var adminUser = await userManager.FindByEmailAsync(adminEmail);

            // 3. If not found, use an existing Admin account.
            if (adminUser == null)
            {
                var existingAdmins =
                    await userManager.GetUsersInRoleAsync(adminRole);

                adminUser = existingAdmins.FirstOrDefault();
            }

            // 4. Create an Admin account only if none exists.
            if (adminUser == null)
            {
                if (string.IsNullOrWhiteSpace(adminPassword))
                {
                    throw new InvalidOperationException(
                        "SeedAdmin:Password must be configured before creating an Admin account.");
                }

                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(
                    adminUser, adminPassword);

                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Unable to create Admin account: " +
                        string.Join(", ", createResult.Errors.Select(e => e.Description)));
                }
            }

            // 5. Ensure the account has the Admin role.
            if (!await userManager.IsInRoleAsync(adminUser, adminRole))
            {
                var addRoleResult = await userManager.AddToRoleAsync(
                    adminUser, adminRole);

                if (!addRoleResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Unable to assign Admin role: " +
                        string.Join(", ", addRoleResult.Errors.Select(e => e.Description)));
                }
            }

            // IMPORTANT:
            // Existing Admin passwords are never reset by this seeder.
        }
    }
}
