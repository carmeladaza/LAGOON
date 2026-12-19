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
                    FullName = "Juan Dela Cruz",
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

            const string vendor3Email = "vendor3@lagoon.pup.edu.ph";
            var vendor3User = await userManager.FindByEmailAsync(vendor3Email);
            if (vendor3User == null)
            {
                vendor3User = new ApplicationUser
                {
                    UserName = vendor3Email,
                    Email = vendor3Email,
                    FullName = "Kuya Ben (Stall 3 Owner)",
                    EmailConfirmed = true
                };
                var vendor3Result = await userManager.CreateAsync(vendor3User, "Vendor@123");
                if (vendor3Result.Succeeded)
                {
                    await userManager.AddToRoleAsync(vendor3User, AppConstants.VendorRole);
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

            if (!await context.VendorApplications.AnyAsync(a => a.UserId == vendor3User.Id))
            {
                context.VendorApplications.Add(new VendorApplication
                {
                    UserId = vendor3User.Id,
                    StallName = "Kuya Ben's Pares & Mami",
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
                        CustomerName = "Juan Dela Cruz",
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

            if (!await context.Stalls.AnyAsync(s => s.OwnerUserId == vendor3User.Id))
            {
                var stall3 = new Stall
                {
                    Name = "Kuya Ben's Pares & Mami",
                    IsOpen = true,
                    OwnerUserId = vendor3User.Id
                };

                context.Stalls.Add(stall3);
                await context.SaveChangesAsync();

                context.Orders.AddRange(
                    new Order
                    {
                        ReferenceNumber = "LGN-2026-0003",
                        CustomerId = studentUser.Id,
                        StallId = stall3.Id,
                        StallName = stall3.Name,
                        CustomerName = "Juan Dela Cruz",
                        CustomerNotes = "Extra chili garlic, separate sabaw",
                        TotalAmount = 135.00m,
                        Status = AppConstants.OrderStatus.Pending,
                        PaymentMethod = "Over-the-Counter Cash upon Pickup",
                        CreatedAt = DateTime.UtcNow.AddMinutes(-2),
                        OrderItems = new List<OrderItem>
                        {
                            new() { ProductName = "Beef Pares w/ Fried Rice", Quantity = 1, UnitPrice = 95.00m },
                            new() { ProductName = "Calamansi Juice", Quantity = 2, UnitPrice = 20.00m }
                        }
                    },
                    new Order
                    {
                        ReferenceNumber = "LGN-2026-0004",
                        CustomerId = studentUser.Id,
                        StallId = stall3.Id,
                        StallName = stall3.Name,
                        CustomerName = "Alex Reyes",
                        CustomerNotes = "No spring onions",
                        TotalAmount = 75.00m,
                        Status = AppConstants.OrderStatus.Preparing,
                        PaymentMethod = "Over-the-Counter Cash upon Pickup",
                        CreatedAt = DateTime.UtcNow.AddMinutes(-8),
                        OrderItems = new List<OrderItem>
                        {
                            new() { ProductName = "Special Beef Mami", Quantity = 1, UnitPrice = 75.00m }
                        }
                    }
                );

                await context.SaveChangesAsync();
            }

            await SeedMenuItemsAsync(context, vendorUser.Id, new[]
            {
                ("Tapsilog", "Beef tapa, sinangag and itlog with spiced vinegar.", 95.00m, true),
                ("Tocilog", "Sweet pork tocino, sinangag and itlog.", 85.00m, true),
                ("Longsilog", "Garlicky Vigan longganisa, sinangag and itlog.", 85.00m, true),
                ("Bangsilog", "Fried daing na bangus, sinangag and itlog.", 95.00m, true),
                ("Sisig Rice Bowl", "Sizzling pork sisig with calamansi over rice.", 85.00m, true),
                ("Adobo Rice Meal", "Pork and chicken adobo with steamed rice.", 80.00m, true),
                ("Lugaw with Tokwa't Baboy", "Rice porridge with fried tofu and pork in soy-vinegar.", 55.00m, false),
                ("Iced Gulaman", "Sago't gulaman with arnibal syrup.", 25.00m, true),
                ("Buko Juice", "Fresh young coconut juice.", 30.00m, true)
            });

            await SeedMenuItemsAsync(context, otherVendorUser.Id, new[]
            {
                ("Fishball (10 pcs)", "Deep-fried fishballs with sweet or spicy sauce.", 20.00m, true),
                ("Kikiam (5 pcs)", "Fried kikiam with sweet-spicy dip.", 25.00m, true),
                ("Kwek-Kwek (5 pcs)", "Orange-battered quail eggs with spiced vinegar.", 30.00m, true),
                ("Tokneneng (3 pcs)", "Battered chicken eggs with sweet sauce.", 35.00m, true),
                ("Isaw ng Manok (3 sticks)", "Grilled chicken intestines with sukang pinakurat.", 30.00m, true),
                ("Betamax (3 sticks)", "Grilled cubes of chicken blood.", 30.00m, false),
                ("Pork Barbecue (2 sticks)", "Sweet-glazed grilled pork skewers.", 50.00m, true),
                ("Turon (2 pcs)", "Saba and langka in crispy caramelized wrapper.", 25.00m, true),
                ("Banana Cue (2 sticks)", "Caramelized fried saba on a stick.", 25.00m, true),
                ("Palamig (Buko Pandan)", "Chilled buko pandan cooler.", 20.00m, true)
            });

            await SeedMenuItemsAsync(context, vendor3User.Id, new[]
            {
                ("Beef Pares w/ Fried Rice", "Braised beef pares with clear soup and fried rice.", 95.00m, true),
                ("Special Beef Mami", "Egg noodle soup with beef and boiled egg.", 75.00m, true),
                ("Pares Overload", "Double beef pares with garlic rice and egg.", 120.00m, true),
                ("Lomi", "Thick egg noodles in rich, starchy pork broth.", 70.00m, true),
                ("Goto", "Rice porridge with beef tripe, toasted garlic and egg.", 60.00m, true),
                ("Pancit Canton", "Stir-fried egg noodles with vegetables and pork.", 60.00m, true),
                ("Siomai Rice (4 pcs)", "Steamed pork siomai with chili-garlic and rice.", 55.00m, true),
                ("Calamansi Juice", "Freshly squeezed calamansi over ice.", 20.00m, true)
            });
        }

        private static async Task SeedMenuItemsAsync(
            ApplicationDbContext context,
            string ownerUserId,
            (string Name, string Description, decimal Price, bool IsAvailable)[] items)
        {
            var stall = await context.Stalls.FirstOrDefaultAsync(s => s.OwnerUserId == ownerUserId);
            if (stall == null || await context.MenuItems.AnyAsync(m => m.StallId == stall.Id))
            {
                return;
            }

            context.MenuItems.AddRange(items.Select(i => new MenuItem
            {
                StallId = stall.Id,
                Name = i.Name,
                Description = i.Description,
                Price = i.Price,
                IsAvailable = i.IsAvailable
            }));

            await context.SaveChangesAsync();
        }
    }
}