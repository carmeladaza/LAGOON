using LAGOON.Constants;
using LAGOON.Models;
using LAGOON.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace LAGOON.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        public AccountController(UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        [HttpGet("sign-up")]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        [HttpPost("sign-up")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.FullName = model.FullName.Trim();
            model.Email = model.Email.Trim();

            var existingUser = await _userManager.FindByEmailAsync(model.Email);
            if (existingUser != null)
            {
                ModelState.AddModelError("Email", "An account with this email address already exists.");
                return View(model);
            }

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

            var roleResult = await _userManager.AddToRoleAsync(user, AppConstants.StudentStaffRole);
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);
                ModelState.AddModelError("", "Sorry, something went wrong while creating your account. Please try again.");
                return View(model);
            }

            TempData["SuccessMessage"] = "Welcome, " + user.FullName + "! Your account for " + user.Email + " has been created.";
            return RedirectToAction("RegisterConfirmation");
        }

        [HttpGet]
        public IActionResult RegisterConfirmation()
        {
            if (TempData["SuccessMessage"] == null)
            {
                return RedirectToAction("Register");
            }

            ViewData["SuccessMessage"] = TempData["SuccessMessage"];
            return View();
        }
    }
}
