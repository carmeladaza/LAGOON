using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LAGOON.Controllers
{
    // TODO (Week 2 - after M1 merges RBAC): Uncomment [Authorize(Roles = "Vendor")]
    // [Authorize(Roles = "Vendor")]
    public class VendorController : Controller
    {
        // Helper check for Week 1 before M1 merges full Identity/RBAC (Issues #1, #6, #7).
        // Replace with User.IsInRole("Vendor") and Vendor.IsApproved DB check once merged.
        private string GetVendorAccountStatus()
        {
            // Allows testing pending/unauthorized views via URL: /Vendor?status=pending or /Vendor?status=unauthorized
            string? testStatus = Request.Query["status"].FirstOrDefault()?.ToLower();
            if (testStatus == "pending" || testStatus == "unauthorized")
            {
                return testStatus;
            }

            // If authentication is active later, check role/claims here:
            if (User?.Identity?.IsAuthenticated == true)
            {
                if (!User.IsInRole("Vendor"))
                {
                    return "unauthorized";
                }
            }

            // Default to approved for Week 1 UI verification
            return "approved";
        }

        private void SetSharedVendorViewData()
        {
            ViewData["StallName"] = "Sample PUP Lagoon Stall";
            ViewData["IsStallOpen"] = true;
        }

        // GET: /Vendor
        public IActionResult Index()
        {
            string status = GetVendorAccountStatus();
            if (status == "pending")
            {
                return View("PendingApproval");
            }
            if (status == "unauthorized")
            {
                return View("UnauthorizedAccess");
            }

            SetSharedVendorViewData();
            ViewData["Title"] = "Vendor Dashboard";
            return View();
        }

        // GET: /Vendor/Menu (Placeholder route for Week 2 Menu Management)
        public IActionResult Menu()
        {
            if (GetVendorAccountStatus() != "approved")
            {
                return RedirectToAction(nameof(Index), new { status = GetVendorAccountStatus() });
            }

            SetSharedVendorViewData();
            ViewData["Title"] = "Menu Management";
            return View();
        }

        // GET: /Vendor/Availability (Placeholder route for Week 2 Stall Availability)
        public IActionResult Availability()
        {
            if (GetVendorAccountStatus() != "approved")
            {
                return RedirectToAction(nameof(Index), new { status = GetVendorAccountStatus() });
            }

            SetSharedVendorViewData();
            ViewData["Title"] = "Stall Availability";
            return View();
        }
    }
}