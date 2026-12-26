using Microsoft.AspNetCore.Identity;

namespace TfiBus.Web.Data;

// Runs once at start-up: makes sure both roles exist and that the account named in ADMIN_EMAIL is an Admin.
// It is safe to run on every start: anything that already exists is left as it is.
//
// It never throws. A problem here (for example a password that breaks the rules) is logged, and the site
// still starts: the public pages must not go down because of an account setting.
public static class IdentitySeeder
{
    public static async Task SeedAsync(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        string? adminEmail,
        string? adminPassword,
        ILogger logger)
    {
        // 1. The roles.
        foreach (string role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
                logger.LogInformation("Created the {Role} role.", role);
            }
        }

        // 2. The admin account.
        if (string.IsNullOrWhiteSpace(adminEmail))
        {
            logger.LogWarning("ADMIN_EMAIL is not set, so no account is made Admin.");
            return;
        }

        ApplicationUser? admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            // No account with this email yet: create it, which needs the password.
            if (string.IsNullOrWhiteSpace(adminPassword))
            {
                logger.LogWarning("No account exists for ADMIN_EMAIL and ADMIN_PASSWORD is not set, so no Admin was created.");
                return;
            }

            admin = new ApplicationUser { UserName = adminEmail, Email = adminEmail };
            IdentityResult created = await userManager.CreateAsync(admin, adminPassword);
            if (!created.Succeeded)
            {
                // Usually ADMIN_PASSWORD breaks the password rules. The descriptions say which rule.
                logger.LogError("Could not create the Admin account: {Errors}",
                    string.Join(" ", created.Errors.Select(error => error.Description)));
                return;
            }
            logger.LogInformation("Created the Admin account.");
        }

        // An existing account (for example one registered on the site) is promoted. Its password is not
        // changed: ADMIN_PASSWORD is only used when the account has to be created.
        if (!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
        {
            await userManager.AddToRoleAsync(admin, AppRoles.Admin);
            logger.LogInformation("Gave the Admin role to the account in ADMIN_EMAIL.");
        }
    }
}
