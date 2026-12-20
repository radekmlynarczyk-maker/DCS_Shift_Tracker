using DcsShiftTracker.Models;
using DcsShiftTracker.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DcsShiftTracker.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<AppUser> _signInManager;

        public AccountController(SignInManager<AppUser> signInManager)
        {
            _signInManager = signInManager;
        }

        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View(new LoginViewModel());
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid) return View(model);

            var result = await _signInManager.PasswordSignInAsync(
                model.UserName, model.Password, model.RememberMe, lockoutOnFailure: true);

            if (result.Succeeded)
            {
                // Ochrona przed Open Redirect - przekierowanie tylko do adresów lokalnych
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    return Redirect(returnUrl);

                // Technolog nie prowadzi wpisów - zaczyna od trendów
                var user = await _signInManager.UserManager.FindByNameAsync(model.UserName);
                if (user != null && await _signInManager.UserManager.IsInRoleAsync(user, "Technolog") &&
                    !await _signInManager.UserManager.IsInRoleAsync(user, "Operator") &&
                    !await _signInManager.UserManager.IsInRoleAsync(user, "Admin"))
                    return RedirectToAction("Index", "Trend");

                return RedirectToAction("Index", "ShiftLog");
            }

            if (result.IsLockedOut)
                ModelState.AddModelError(string.Empty, "Konto zostało czasowo zablokowane po zbyt wielu nieudanych próbach logowania.");
            else
                ModelState.AddModelError(string.Empty, "Nieprawidłowy login lub hasło.");

            return View(model);
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }

        [AllowAnonymous]
        public IActionResult AccessDenied() => View();
    }
}
