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
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var env = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            string[] roles = { AppConstants.StudentStaffRole, AppConstants.VendorRole, AppConstants.AdminRole };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            var adminEmail = config["SeedAdmin:Email"];
            var adminPassword = config["SeedAdmin:Password"];

            if (!string.IsNullOrEmpty(adminEmail) && !string.IsNullOrEmpty(adminPassword)
                && await userManager.FindByEmailAsync(adminEmail) == null)
            {
                var admin = new ApplicationUser
                {
                    FullName = "System Admin",
                    Email = adminEmail,
                    UserName = adminEmail,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(admin, adminPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, AppConstants.AdminRole);
                }
            }

            if (env.IsDevelopment())
            {
                await SeedDemoDataAsync(userManager, context);
            }
        }

        private static async Task SeedDemoDataAsync(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            const string demoStudentEmail = "student1@iskolarngbayan.pup.edu.ph";
            var studentUser = await userManager.FindByEmailAsync(demoStudentEmail);
            if (studentUser == null)
            {
                studentUser = new ApplicationUser
                {
                    UserName = demoStudentEmail,
                    Email = demoStudentEmail,
                    FullName = "Juan Dela Cruz (BSCS 2-1N)",
                    EmailConfirmed = true
                };
                var studentResult = await userManager.CreateAsync(studentUser, "Student@123");
                if (studentResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(studentUser, AppConstants.StudentStaffRole);
                }
            }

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
                var vendorResult = await userManager.CreateAsync(vendorUser, "Vendor@123");
                if (vendorResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(vendorUser, AppConstants.VendorRole);
                }
            }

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
                var otherVendorResult = await userManager.CreateAsync(otherVendorUser, "Vendor@123");
                if (otherVendorResult.Succeeded)
                {
                    await userManager.AddToRoleAsync(otherVendorUser, AppConstants.VendorRole);
                }
            }

            if (!await context.VendorApplications.AnyAsync(a => a.UserId == vendorUser.Id))
            {
                context.VendorApplications.Add(new VendorApplication
                {
                    UserId = vendorUser.Id,
                    StallName = "Ate Rica's Lagoon Silog",
                    Status = VendorApplicationStatus.Approved
                });
            }

            if (!await context.VendorApplications.AnyAsync(a => a.UserId == otherVendorUser.Id))
            {
                context.VendorApplications.Add(new VendorApplication
                {
                    UserId = otherVendorUser.Id,
                    StallName = "Other Stall (Restricted)",
                    Status = VendorApplicationStatus.Approved
                });
            }

            await context.SaveChangesAsync();

            if (!await context.Stalls.AnyAsync())
            {
                var stall1 = new Stall
                {
                    Name = "Ate Rica's Lagoon Silog",
                    IsOpen = true,
                    OwnerUserId = vendorUser.Id
                };

                var otherStall = new Stall
                {
                    Name = "Other Stall (Restricted)",
                    IsOpen = true,
                    OwnerUserId = otherVendorUser.Id
                };

                context.Stalls.AddRange(stall1, otherStall);
                await context.SaveChangesAsync();

                context.Orders.AddRange(
                    new Order
                    {
                        ReferenceNumber = "LGN-2026-0001",
                        CustomerId = studentUser.Id,
                        StallId = stall1.Id,
                        StallName = stall1.Name,
                        CustomerName = "Juan Dela Cruz (BSCS 2-1N)",
                        CustomerNotes = "Extra garlic rice, pickup at 12:15 PM",
                        TotalAmount = 145.00m,
                        Status = AppConstants.OrderStatus.Pending,
                        PaymentMethod = "Over-the-Counter Cash upon Pickup",
                        CreatedAt = DateTime.UtcNow.AddMinutes(-3),
                        OrderItems = new List<OrderItem>
                        {
                            new() { ProductName = "Tapsilog", Quantity = 1, UnitPrice = 95.00m },
                            new() { ProductName = "Iced Gulaman", Quantity = 2, UnitPrice = 25.00m }
                        }
                    },
                    new Order
                    {
                        ReferenceNumber = "LGN-2026-0002",
                        CustomerId = studentUser.Id,
                        StallId = stall1.Id,
                        StallName = stall1.Name,
                        CustomerName = "Maria Santos",
                        CustomerNotes = "Less ice",
                        TotalAmount = 85.00m,
                        Status = AppConstants.OrderStatus.Preparing,
                        PaymentMethod = "Over-the-Counter Cash upon Pickup",
                        CreatedAt = DateTime.UtcNow.AddMinutes(-10),
                        OrderItems = new List<OrderItem>
                        {
                            new() { ProductName = "Sisig Rice Bowl", Quantity = 1, UnitPrice = 85.00m }
                        }
                    },
                    new Order
                    {
                        ReferenceNumber = "LGN-2026-9999",
                        CustomerId = studentUser.Id,
                        StallId = otherStall.Id,
                        StallName = otherStall.Name,
                        CustomerName = "Private Other Stall Customer",
                        TotalAmount = 120.00m,
                        Status = AppConstants.OrderStatus.Pending,
                        PaymentMethod = "Over-the-Counter Cash upon Pickup",
                        CreatedAt = DateTime.UtcNow
                    }
                );

                await context.SaveChangesAsync();
            }
        }
    }
}
