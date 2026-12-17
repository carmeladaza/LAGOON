using LAGOON.Constants;
using LAGOON.Data;
using LAGOON.Models;
using LAGOON.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;


namespace LAGOON.Controllers
{
    public class VendorApplicationController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public VendorApplicationController(UserManager<ApplicationUser> userManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [HttpGet("vendor/apply")]
        public IActionResult Apply()
        {
            return View(new VendorApplicationViewModel());
        }

        [HttpPost("vendor/apply")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Apply(VendorApplicationViewModel model)
        {
            if (!AppConstants.StallCategories.Contains(model.Category))
            {
                ModelState.AddModelError("Category", "Please choose a category from the list");
            }
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.FullName = model.FullName.Trim();
            model.Email = model.Email.Trim();
            model.StallName = model.StallName.Trim();
            model.StallNumber= model.StallNumber.Trim();
            model.Description = model.Description.Trim();

            if (await _userManager.FindByEmailAsync(model.Email)!=null)
            {
                ModelState.AddModelError("Email", "An account with this email address already exists.");
                return View(model);
            }

            bool stallTaken = await _context.VendorApplications.AnyAsync(a => a.StallNumber == model.StallNumber && a.Status != VendorApplicationStatus.Rejected);
            if (stallTaken)
            {
                ModelState.AddModelError("StallNumber", "This stall number already has a pending or approved application.");
                return View(model);
            }

            await using var transaction = await
                _context.Database.BeginTransactionAsync();
                    
              
            var user = new ApplicationUser();
            user.FullName = model.FullName;
            user.Email = model.Email;
            user.UserName = model.Email;

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                string passwordErrors = "";

                foreach (var error in result.Errors)
                {
                    if (error.Code.StartsWith("Password"))
                    {
                        passwordErrors = passwordErrors + error.Description + " ";
                    }
                    else if (error.Code == "DuplicateEmail" || error.Code == "DuplicateUserName")
                    {
                        ModelState.AddModelError("Email", "An account with this email address already exists.");
                    }
                    else
                    {
                        ModelState.AddModelError("", error.Description);
                    }
                }

                if (passwordErrors != "")
                {
                    ModelState.AddModelError("Password", passwordErrors.Trim());
                }

                return View(model);
            }

            var application = new VendorApplication();
            application.UserId = user.Id;
            application.StallName= model.StallName;
            application.StallNumber = model.StallNumber;
            application.Category = model.Category;
            application.Description = model.Description;
            application.Status = VendorApplicationStatus.PendingApproval;
            application.SubmittedAt = DateTime.UtcNow;


            _context.VendorApplications.Add(application);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["SuccessMessage"] = "Thank you, " + user.FullName + "! Your account for " + application.StallName + " (Stall " + application.StallNumber + ") has been submitted and is pending approval. "
                + "A System Admin will verify your eligibility before you can use vendor features.";

            return RedirectToAction("Submitted");
        }

        [HttpGet ("vendor/apply/submitted")]
        public IActionResult Submitted()
        {
            if (TempData["SuccessMessage"] == null)
            {
                return RedirectToAction("Apply");
            }

            ViewData["SuccessMessage"] = TempData["SuccessMessage"];
            return View();
        }
    }
}
