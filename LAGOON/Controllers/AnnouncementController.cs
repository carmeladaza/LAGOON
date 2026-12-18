using LAGOON.Constants;
using LAGOON.Data;
using LAGOON.Models;
using LAGOON.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LAGOON.Controllers;

public sealed class AnnouncementController(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var announcements = await context.Announcements
            .AsNoTracking()
            .Where(announcement => announcement.IsPublished)
            .Include(announcement => announcement.Stall)
            .OrderByDescending(announcement => announcement.CreatedAtUtc)
            .ToListAsync();

        return View(announcements);
    }

    [Authorize(Policy = AppConstants.AdminPolicy)]
    [HttpGet("admin/announcements")]
    public async Task<IActionResult> Admin()
    {
        var announcements = await context.Announcements
            .AsNoTracking()
            .Include(announcement => announcement.Stall)
            .OrderByDescending(announcement => announcement.CreatedAtUtc)
            .ToListAsync();

        return View("Admin", announcements);
    }

    [Authorize(Policy = AppConstants.AdminPolicy)]
    [HttpGet("admin/announcements/create")]
    public IActionResult CreateAdmin() => View(new AnnouncementInputViewModel());

    [Authorize(Policy = AppConstants.AdminPolicy)]
    [HttpPost("admin/announcements/create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateAdmin(AnnouncementInputViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var userId = userManager.GetUserId(User);
        if (string.IsNullOrWhiteSpace(userId)) return Forbid();

        context.Announcements.Add(new Announcement
        {
            Title = model.Title.Trim(),
            Content = model.Content.Trim(),
            SourceType = AnnouncementSourceType.Admin,
            PublisherUserId = userId
        });
        await context.SaveChangesAsync();

        TempData["SuccessMessage"] = "The admin announcement was published.";
        return RedirectToAction(nameof(Admin));
    }

    [Authorize(Policy = AppConstants.ApprovedVendorPolicy)]
    [HttpGet("vendor/announcements/create")]
    public IActionResult CreateVendor() => View(new AnnouncementInputViewModel());

    [Authorize(Policy = AppConstants.ApprovedVendorPolicy)]
    [HttpPost("vendor/announcements/create")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateVendor(AnnouncementInputViewModel model)
    {
        var userId = userManager.GetUserId(User);
        var stall = string.IsNullOrWhiteSpace(userId)
            ? null
            : await context.Stalls.FirstOrDefaultAsync(stall => stall.OwnerUserId == userId);

        if (stall is null)
        {
            ModelState.AddModelError(string.Empty, "Your approved vendor account is not associated with a stall.");
        }

        if (!ModelState.IsValid) return View(model);

        context.Announcements.Add(new Announcement
        {
            Title = model.Title.Trim(),
            Content = model.Content.Trim(),
            SourceType = AnnouncementSourceType.Vendor,
            PublisherUserId = userId!,
            StallId = stall!.Id
        });
        await context.SaveChangesAsync();

        TempData["SuccessMessage"] = "The vendor announcement was published.";
        return RedirectToAction(nameof(Index));
    }
}
