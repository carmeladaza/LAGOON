using LAGOON.Constants;
using LAGOON.Data;
using LAGOON.Models;
using LAGOON.Services;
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
        private const int MaxReviewNotesLength = 500;

        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IActivityPostStore _activityPostStore;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IActivityPostStore activityPostStore)
        {
            _context = context;
            _userManager = userManager;
            _activityPostStore = activityPostStore;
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
            model.PendingPosts = _activityPostStore.GetPending().Count;
            model.Announcements = await _context.Announcements.CountAsync(announcement => announcement.IsPublished);

            return View(model);
        }

        [HttpGet("admin/vendor-applications")]
        public async Task<IActionResult> VendorApplications(VendorApplicationStatus status = VendorApplicationStatus.PendingApproval)
        {
            var applications = await _context.VendorApplications
                .AsNoTracking()
                .Include(a => a.User)
                .Where(a => a.Status == status)
                .OrderBy(a => a.SubmittedAt)
                .ToListAsync();

            ViewData["Status"] = status;
            return View(applications);
        }

        [HttpGet("admin/vendor-applications/{id:int}")]
        public async Task<IActionResult> VendorApplicationDetails(int id)
        {
            return await ReviewPageAsync(id, null, null);
        }

        [HttpGet("admin/posts")]
        public IActionResult PostReview()
        {
            return View(_activityPostStore.GetPending());
        }

        [HttpPost("admin/posts/{id:guid}/approve")]
        [ValidateAntiForgeryToken]
        public IActionResult ApprovePost(Guid id)
        {
            var post = _activityPostStore.Find(id);
            if (post is null) return NotFound();

            var problems = GetPostApprovalProblems(post);
            if (problems.Count > 0)
            {
                TempData["ErrorMessage"] = string.Join(" ", problems);
                return RedirectToAction(nameof(PostReview));
            }

            _activityPostStore.SetStatus(id, ActivityPostStatus.Approved);
            TempData["SuccessMessage"] = "The post was approved and is now eligible for public display.";
            return RedirectToAction(nameof(PostReview));
        }

        [HttpPost("admin/posts/{id:guid}/reject")]
        [ValidateAntiForgeryToken]
        public IActionResult RejectPost(Guid id)
        {
            if (!_activityPostStore.SetStatus(id, ActivityPostStatus.Rejected)) return NotFound();
            TempData["SuccessMessage"] = "The post was rejected and will remain hidden from the public.";
            return RedirectToAction(nameof(PostReview));
        }

        private static List<string> GetPostApprovalProblems(ActivityPost post)
        {
            var problems = new List<string>();

            if (string.IsNullOrWhiteSpace(post.Title) ||
                string.IsNullOrWhiteSpace(post.PostedByName) ||
                string.IsNullOrWhiteSpace(post.PostType) ||
                string.IsNullOrWhiteSpace(post.Description) ||
                string.IsNullOrWhiteSpace(post.Location))
            {
                problems.Add("All required post information must be complete.");
            }

            if (post.Date.Date < DateTime.Today ||
                (post.Date.Date == DateTime.Today && post.Time < DateTime.Now.TimeOfDay))
            {
                problems.Add("The post date and time cannot be in the past.");
            }

            if (post.PostType.Equals("Latag", StringComparison.OrdinalIgnoreCase) &&
                post.IsSalesRelated && string.IsNullOrWhiteSpace(post.ItemDescription))
            {
                problems.Add("Sales-related Latag posts must include an item description.");
            }

            return problems;
        }

        [HttpPost("admin/vendor-applications/{id:int}/approve")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, string? reviewNotes, bool eligibilityConfirmed)
        {
            var application = await _context.VendorApplications
                .Include(a => a.User)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (application == null)
            {
                return NotFound();
            }

            if (application.Status != VendorApplicationStatus.PendingApproval)
            {
                TempData["ErrorMessage"] = "This application has already been reviewed.";
                return RedirectToAction(nameof(VendorApplicationDetails), new { id });
            }

            reviewNotes = reviewNotes?.Trim();

            foreach (var problem in await GetEligibilityProblemsAsync(application))
            {
                ModelState.AddModelError("", problem);
            }

            if (!eligibilityConfirmed)
            {
                ModelState.AddModelError("", "Confirm that you manually verified the applicant is a permanent PUP Lagoon food stall owner.");
            }

            if (reviewNotes != null && reviewNotes.Length > MaxReviewNotesLength)
            {
                ModelState.AddModelError("", "Notes must be " + MaxReviewNotesLength + " characters or fewer.");
            }

            if (!ModelState.IsValid)
            {
                return await ReviewPageAsync(id, reviewNotes, null);
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            application.Status = VendorApplicationStatus.Approved;
            application.ReviewedAt = DateTime.UtcNow;
            application.ReviewNotes = string.IsNullOrEmpty(reviewNotes) ? null : reviewNotes;
            await _context.SaveChangesAsync();

            var applicant = application.User!;
            if (!await _userManager.IsInRoleAsync(applicant, AppConstants.VendorRole))
            {
                var roleResult = await _userManager.AddToRoleAsync(applicant, AppConstants.VendorRole);
                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();
                    _context.ChangeTracker.Clear();
                    ModelState.AddModelError("", "The Vendor role could not be granted, so the application was not approved. Please try again.");
                    return await ReviewPageAsync(id, reviewNotes, null);
                }
            }

            await transaction.CommitAsync();

            TempData["SuccessMessage"] = application.StallName + " (Stall " + application.StallNumber + ") was approved. "
                + applicant.FullName + " now has vendor access.";
            return RedirectToAction(nameof(VendorApplications));
        }

        [HttpPost("admin/vendor-applications/{id:int}/reject")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string? rejectionReason)
        {
            var application = await _context.VendorApplications
                .Include(a => a.User)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (application == null)
            {
                return NotFound();
            }

            if (application.Status != VendorApplicationStatus.PendingApproval)
            {
                TempData["ErrorMessage"] = "This application has already been reviewed.";
                return RedirectToAction(nameof(VendorApplicationDetails), new { id });
            }

            rejectionReason = rejectionReason?.Trim();

            if (string.IsNullOrEmpty(rejectionReason))
            {
                ModelState.AddModelError("", "Enter a reason for rejecting this application.");
            }
            else if (rejectionReason.Length > MaxReviewNotesLength)
            {
                ModelState.AddModelError("", "The reason must be " + MaxReviewNotesLength + " characters or fewer.");
            }

            if (!ModelState.IsValid)
            {
                return await ReviewPageAsync(id, null, rejectionReason);
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            application.Status = VendorApplicationStatus.Rejected;
            application.ReviewedAt = DateTime.UtcNow;
            application.ReviewNotes = rejectionReason;
            await _context.SaveChangesAsync();

            if (application.User != null && await _userManager.IsInRoleAsync(application.User, AppConstants.VendorRole))
            {
                var roleResult = await _userManager.RemoveFromRoleAsync(application.User, AppConstants.VendorRole);
                if (!roleResult.Succeeded)
                {
                    await transaction.RollbackAsync();
                    _context.ChangeTracker.Clear();
                    ModelState.AddModelError("", "The Vendor role could not be removed, so the application was not rejected. Please try again.");
                    return await ReviewPageAsync(id, null, rejectionReason);
                }
            }

            await transaction.CommitAsync();

            TempData["SuccessMessage"] = application.StallName + " (Stall " + application.StallNumber + ") was rejected.";
            return RedirectToAction(nameof(VendorApplications));
        }

        private async Task<IActionResult> ReviewPageAsync(int id, string? approvalNotes, string? rejectionReason)
        {
            var application = await _context.VendorApplications
                .AsNoTracking()
                .Include(a => a.User)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (application == null)
            {
                return NotFound();
            }

            var model = new VendorApplicationReviewViewModel();
            model.Id = application.Id;
            model.ApplicantName = application.User?.FullName ?? "";
            model.Email = application.User?.Email ?? "";
            model.StallName = application.StallName;
            model.StallNumber = application.StallNumber;
            model.Category = application.Category;
            model.Description = application.Description;
            model.Status = application.Status;
            model.SubmittedAt = application.SubmittedAt;
            model.ReviewedAt = application.ReviewedAt;
            model.ExistingReviewNotes = application.ReviewNotes;
            model.ApprovalNotes = approvalNotes;
            model.RejectionReason = rejectionReason;

            if (application.Status == VendorApplicationStatus.PendingApproval)
            {
                model.EligibilityProblems = await GetEligibilityProblemsAsync(application);
            }

            return View(nameof(VendorApplicationDetails), model);
        }

        private async Task<List<string>> GetEligibilityProblemsAsync(VendorApplication application)
        {
            var problems = new List<string>();

            if (application.User == null)
            {
                problems.Add("The applicant account no longer exists.");
                return problems;
            }

            if (string.IsNullOrWhiteSpace(application.User.FullName))
            {
                problems.Add("The applicant's full name is missing.");
            }

            if (string.IsNullOrWhiteSpace(application.User.Email))
            {
                problems.Add("The applicant's email address is missing.");
            }

            if (string.IsNullOrWhiteSpace(application.StallName))
            {
                problems.Add("The stall name is missing.");
            }

            if (string.IsNullOrWhiteSpace(application.StallNumber))
            {
                problems.Add("The stall number is missing.");
            }

            if (!AppConstants.StallCategories.Contains(application.Category))
            {
                problems.Add("The stall category is not one of the allowed categories.");
            }

            if (string.IsNullOrWhiteSpace(application.Description))
            {
                problems.Add("The stall description is missing.");
            }

            bool stallTaken = await _context.VendorApplications.AnyAsync(a =>
                a.Id != application.Id
                && a.StallNumber == application.StallNumber
                && a.Status == VendorApplicationStatus.Approved);

            if (stallTaken)
            {
                problems.Add("Stall " + application.StallNumber + " already belongs to an approved vendor.");
            }

            return problems;
        }
    }
}
