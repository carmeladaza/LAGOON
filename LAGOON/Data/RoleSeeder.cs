using LAGOON.Constants;
using LAGOON.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace LAGOON.Data
{
    public static class RoleSeeder
    {
        public static async Task SeedRolesAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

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

            if (!await roleManager.RoleExistsAsync(AppConstants.VendorRole))
            {
                await roleManager.CreateAsync(new IdentityRole(AppConstants.VendorRole));
            }

            // Seed default demo vendor account
            const string demoVendorEmail = "vendor1@lagoon.pup.edu.ph";
            var vendorUser = await userManager.FindByEmailAsync(demoVendorEmail);
            if (vendorUser == null)
            {
                vendorUser = new ApplicationUser
                {
                    UserName = demoVendorEmail,
                    Email = demoVendorEmail,
                    FullName = "Lagoon Stall 1 Owner",
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(vendorUser, "Vendor@123");
                await userManager.AddToRoleAsync(vendorUser, AppConstants.VendorRole);
            }

            // Seed second vendor account so otherStall satisfies the AspNetUsers foreign key
            const string otherVendorEmail = "vendor2@lagoon.pup.edu.ph";
            var otherVendorUser = await userManager.FindByEmailAsync(otherVendorEmail);
            if (otherVendorUser == null)
            {
                otherVendorUser = new ApplicationUser
                {
                    UserName = otherVendorEmail,
                    Email = otherVendorEmail,
                    FullName = "Lagoon Stall 2 Owner",
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(otherVendorUser, "Vendor@123");
                await userManager.AddToRoleAsync(otherVendorUser, AppConstants.VendorRole);
            }

            if (!await context.Stalls.AnyAsync())
            {
                var stall1 = new Stall
                {
                    Name = "Ate Rica's Lagoon Silog",
                    IsOpen = true,
                    IsApproved = true,
                    OwnerUserId = vendorUser.Id
                };

                var otherStall = new Stall
                {
                    Name = "Other Stall (Restricted)",
                    IsOpen = true,
                    IsApproved = true,
                    OwnerUserId = otherVendorUser.Id
                };

                context.Stalls.AddRange(stall1, otherStall);
                await context.SaveChangesAsync();

                context.Orders.AddRange(
                    new Order
                    {
                        ReferenceNumber = "LGN-2026-0001",
                        StallId = stall1.Id,
                        CustomerName = "Juan Dela Cruz (BSCS 2-1N)",
                        CustomerNotes = "Extra garlic rice, pickup at 12:15 PM",
                        TotalAmount = 145.00m,
                        Status = "Pending",
                        CreatedAt = DateTime.UtcNow.AddMinutes(-3),
                        Items = new List<OrderItem>
                        {
                            new() { ProductName = "Tapsilog", Quantity = 1, UnitPrice = 95.00m },
                            new() { ProductName = "Iced Gulaman", Quantity = 2, UnitPrice = 25.00m }
                        }
                    },
                    new Order
                    {
                        ReferenceNumber = "LGN-2026-0002",
                        StallId = stall1.Id,
                        CustomerName = "Maria Santos",
                        CustomerNotes = "Less ice",
                        TotalAmount = 85.00m,
                        Status = "Preparing",
                        CreatedAt = DateTime.UtcNow.AddMinutes(-10),
                        Items = new List<OrderItem>
                        {
                            new() { ProductName = "Sisig Rice Bowl", Quantity = 1, UnitPrice = 85.00m }
                        }
                    },
                    new Order
                    {
                        ReferenceNumber = "LGN-2026-9999",
                        StallId = otherStall.Id,
                        CustomerName = "Private Other Stall Customer",
                        TotalAmount = 120.00m,
                        Status = "Pending",
                        CreatedAt = DateTime.UtcNow
                    }
                );

                await context.SaveChangesAsync();
            }
        }
    }
}