using InsuranceClaimManagement.Constants;
using InsuranceClaimManagement.Models;
using InsuranceClaimManagement.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace InsuranceClaimManagement.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser>
            _userManager;

        private readonly SignInManager<ApplicationUser>
            _signInManager;


        // Constructor Dependency Injection

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }


        // ==========================================
        // GET: Account/Login
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction(
                    "Index", "Dashboard");
            }

            var model = new LoginViewModel
            {
                ReturnUrl = returnUrl
            };

            return View(model);
        }


        // ==========================================
        // POST: Account/Login
        // ==========================================

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model)
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction(
                    "Index", "Dashboard");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 1. Find user by email

            var user = await _userManager.FindByEmailAsync(
                model.Email.Trim());

            // 2. Validate account existence and status

            if (user == null || !user.IsActive)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password, " +
                    "or the account is unavailable.");

                return View(model);
            }

            // 3. Validate credentials

            var result = await _signInManager
                .PasswordSignInAsync(
                    user,
                    model.Password,
                    model.RememberMe,
                    lockoutOnFailure: true);

            // 4. Handle failed authentication

            if (!result.Succeeded)
            {
                if (result.RequiresTwoFactor)
                {
                    await _signInManager.SignOutAsync();
                }

                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password, " +
                    "or the account is unavailable.");

                return View(model);
            }

            // 5. Verify assigned application role

            var roles = await _userManager.GetRolesAsync(user);

            bool hasValidRole =
                roles.Contains(RolesNames.Admin) ||
                roles.Contains(RolesNames.Policyholder) ||
                roles.Contains(RolesNames.Reviewer);

            if (!hasValidRole)
            {
                await _signInManager.SignOutAsync();

                ModelState.AddModelError(
                    string.Empty,
                    "Your account has no application access.");

                return View(model);
            }

            // 6. Redirect to originally requested local page

            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) &&
                Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            // 7. Redirect to role-based dashboard

            return RedirectToAction(
                "Index", "Dashboard");
        }


        // ==========================================
        // POST: Account/Logout
        // ==========================================

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction(nameof(Login));
        }


        // ==========================================
        // GET: Account/AccessDenied
        // ==========================================

        [HttpGet]
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            Response.StatusCode = 403;

            return View();
        }
    }
}