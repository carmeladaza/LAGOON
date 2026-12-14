using LAGOON.Constants;
using LAGOON.Models;
using Microsoft.AspNetCore.Identity;

namespace LAGOON.Data
{
    public static class RoleSeeder
    {
        public static async Task SeedRolesAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            string[] roles = { AppConstants.StudentStaffRole, AppConstants.VendorRole, AppConstants.AdminRole };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // Admin account comes from user secrets (SeedAdmin:Email / SeedAdmin:Password), never appsettings.json.
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var adminEmail = config["SeedAdmin:Email"];
            var adminPassword = config["SeedAdmin:Password"];

            if (!string.IsNullOrEmpty(adminEmail) && !string.IsNullOrEmpty(adminPassword)
                && await userManager.FindByEmailAsync(adminEmail) == null)
            {
                var admin = new ApplicationUser();
                admin.FullName = "System Admin";
                admin.Email = adminEmail;
                admin.UserName = adminEmail;
                admin.EmailConfirmed = true;

                var result = await userManager.CreateAsync(admin, adminPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, AppConstants.AdminRole);
                }
            }
        }
    }
}
