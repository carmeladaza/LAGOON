using LAGOON.Constants;
using LAGOON.Data;
using LAGOON.Models;
using LAGOON.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LAGOON.Controllers
{
    [Authorize(Policy = AppConstants.AdminPolicy)]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var admin = await _userManager.GetUserAsync(User);

            var counts = await _context.VendorApplications
                .GroupBy(a => a.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync();

            var model = new AdminDashboardViewModel();
            model.AdminName = admin?.FullName ?? "System Admin";
            model.PendingVendorApplications = counts.FirstOrDefault(c => c.Status == VendorApplicationStatus.PendingApproval)?.Count ?? 0;
            model.ApprovedVendors = counts.FirstOrDefault(c => c.Status == VendorApplicationStatus.Approved)?.Count ?? 0;
            model.RejectedVendorApplications = counts.FirstOrDefault(c => c.Status == VendorApplicationStatus.Rejected)?.Count ?? 0;

            return View(model);
        }
    }
}
