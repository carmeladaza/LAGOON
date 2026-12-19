using System.Security.Claims;
using System.Text.Json;
using LAGOON.Constants;
using LAGOON.Data;
using LAGOON.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace LAGOON.Tests.TestHelpers;

public static class TestDb
{
    public static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        var context = new ApplicationDbContext(options);

        foreach (var role in new[] { AppConstants.StudentStaffRole, AppConstants.VendorRole, AppConstants.AdminRole })
        {
            context.Roles.Add(new IdentityRole(role) { NormalizedName = role.ToUpperInvariant() });
        }
        context.SaveChanges();
        return context;
    }

    public static UserManager<ApplicationUser> CreateUserManager(ApplicationDbContext context)
    {
        return new UserManager<ApplicationUser>(
            new UserStore<ApplicationUser>(context),
            Options.Create(new IdentityOptions()),
            new PasswordHasher<ApplicationUser>(),
            Array.Empty<IUserValidator<ApplicationUser>>(),
            Array.Empty<IPasswordValidator<ApplicationUser>>(),
            new UpperInvariantLookupNormalizer(),
            new IdentityErrorDescriber(),
            null!,
            NullLogger<UserManager<ApplicationUser>>.Instance);
    }

    public static ApplicationUser AddUser(ApplicationDbContext context, string fullName, string? role = null)
    {
        var email = fullName.Replace(" ", ".").ToLowerInvariant() + "@" + AppConstants.PupEmailDomain;
        var user = new ApplicationUser
        {
            FullName = fullName,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant()
        };
        context.Users.Add(user);

        if (role != null)
        {
            var roleId = context.Roles.Single(r => r.Name == role).Id;
            context.UserRoles.Add(new IdentityUserRole<string> { UserId = user.Id, RoleId = roleId });
        }

        context.SaveChanges();
        return user;
    }

    public static Stall AddStall(ApplicationDbContext context, ApplicationUser owner, string name, bool isOpen = true)
    {
        var stall = new Stall { Name = name, OwnerUserId = owner.Id, IsOpen = isOpen };
        context.Stalls.Add(stall);
        context.SaveChanges();
        return stall;
    }

    public static MenuItem AddMenuItem(ApplicationDbContext context, Stall stall, string name, decimal price = 50, bool available = true)
    {
        var item = new MenuItem { StallId = stall.Id, Name = name, Price = price, IsAvailable = available };
        context.MenuItems.Add(item);
        context.SaveChanges();
        return item;
    }

    public static Order AddOrder(ApplicationDbContext context, ApplicationUser customer, Stall stall, string status,
        string? referenceNumber = null, DateTime? readyAt = null, DateTime? createdAt = null)
    {
        var order = new Order
        {
            ReferenceNumber = referenceNumber ?? "LGN-" + Guid.NewGuid().ToString("N")[..8],
            CustomerId = customer.Id,
            CustomerName = customer.FullName,
            StallId = stall.Id,
            StallName = stall.Name,
            TotalAmount = 100,
            Status = status,
            ReadyAt = readyAt,
            CreatedAt = createdAt ?? DateTime.UtcNow
        };
        context.Orders.Add(order);
        context.SaveChanges();
        return order;
    }

    public static VendorApplication AddApplication(ApplicationDbContext context, ApplicationUser user, string stallNumber,
        VendorApplicationStatus status = VendorApplicationStatus.PendingApproval, string stallName = "Kusina ni Aling Nena",
        string category = "Meals")
    {
        var application = new VendorApplication
        {
            UserId = user.Id,
            StallName = stallName,
            StallNumber = stallNumber,
            Category = category,
            Description = "Lutong bahay",
            Status = status
        };
        context.VendorApplications.Add(application);
        context.SaveChanges();
        return application;
    }

    public static ClaimsPrincipal Principal(ApplicationUser? user, string? role = null)
    {
        if (user == null)
        {
            return new ClaimsPrincipal(new ClaimsIdentity());
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Name, user.UserName ?? user.FullName)
        };
        if (role != null)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "Test"));
    }

    public static T SignIn<T>(T controller, ApplicationUser? user, string? role = null) where T : Controller
    {
        var httpContext = new DefaultHttpContext { User = Principal(user, role) };
        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
        controller.TempData = new TempDataDictionary(httpContext, new MemoryTempDataProvider());
        return controller;
    }

    public static JsonElement ToJson(object? value)
    {
        return JsonSerializer.SerializeToElement(value);
    }

    private sealed class MemoryTempDataProvider : ITempDataProvider
    {
        private IDictionary<string, object> _values = new Dictionary<string, object>();

        public IDictionary<string, object> LoadTempData(HttpContext context) => _values;

        public void SaveTempData(HttpContext context, IDictionary<string, object> values) => _values = values;
    }
}
