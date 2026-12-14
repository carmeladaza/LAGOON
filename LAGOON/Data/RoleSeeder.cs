using LAGOON.Constants;
using Microsoft.AspNetCore.Identity;

namespace LAGOON.Data
{
    public static class RoleSeeder
    {
        public static async Task SeedRolesAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            if (!await roleManager.RoleExistsAsync(AppConstants.StudentStaffRole)) 
            {
                await roleManager.CreateAsync(new IdentityRole(AppConstants.StudentStaffRole));
            }
        }
    }
}
