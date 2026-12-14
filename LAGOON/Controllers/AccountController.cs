using LAGOON.Constants;
using LAGOON.Models;
using LAGOON.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using LAGOON.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace LAGOON.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;

        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDbContext _context;

        public AccountController(UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager, ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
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

        [HttpGet("login")]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View(new LoginViewModel { ReturnUrl=returnUrl});
        }

        [HttpPost("login")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.Email = model.Email.Trim();

            var result = await _signInManager.PasswordSignInAsync(
                model.Email, model.Password, model.RememberMe, lockoutOnFailure: true);

            if (result.IsLockedOut)
            {
                ModelState.AddModelError("", "Too many failed attempts. Please try again in a few minutes.");
                model.Password = "";
                return View(model);
            }

            if (!result.Succeeded)
            {
                // Same message for unknown email and wrong password so no account details are revealed.
                ModelState.AddModelError("", "Invalid email or password.");
                model.Password = "";
                return View(model);
            }

            if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user != null)
            {
                if (await _userManager.IsInRoleAsync(user, AppConstants.StudentStaffRole))
                {
                    return RedirectToAction("Index", "Customer");
                }

                bool pendingVendor = await _context.VendorApplications.AnyAsync(a =>
                    a.UserId == user.Id && a.Status == VendorApplicationStatus.PendingApproval);
                if (pendingVendor)
                {
                    TempData["InfoMessage"] = "Your vendor application is still pending approval. "
                        + "Vendor features will be available once a System Admin approves it.";
                }
            }

            return RedirectToAction("Index", "Home");
        }

        [HttpPost("logout")]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Index", "Home");
        }

        [HttpGet("access-denied")]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
