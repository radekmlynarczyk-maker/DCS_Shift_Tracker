using DcsShiftTracker.Models;
using DcsShiftTracker.Models.ViewModels;
using DcsShiftTracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DcsShiftTracker.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;

        public AccountController(SignInManager<AppUser> signInManager, UserManager<AppUser> userManager)
        {
            _signInManager = signInManager;
            _userManager = userManager;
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
                var user = await _userManager.FindByNameAsync(model.UserName);

                // Hasło tymczasowe nadane przez administratora - najpierw obowiązkowa zmiana
                if (user != null && user.MustChangePassword)
                    return RedirectToAction(nameof(ChangePassword), new { returnUrl });

                return RedirectAfterLogin(user, returnUrl);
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

        // GET: /Account/ChangePassword  - zmiana hasła (dobrowolna lub wymuszona po haśle tymczasowym)
        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword(string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            ViewData["Forced"] = User.HasClaim(AppClaimsPrincipalFactory.MustChangePasswordClaim, "true");
            return View(new ChangePasswordViewModel());
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model, string returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            ViewData["Forced"] = User.HasClaim(AppClaimsPrincipalFactory.MustChangePasswordClaim, "true");

            if (ModelState.IsValid && model.NewPassword == model.CurrentPassword)
                ModelState.AddModelError(nameof(model.NewPassword), "Nowe hasło musi się różnić od obecnego.");

            if (!ModelState.IsValid) return View(model);

            var user = await _userManager.GetUserAsync(User);
            if (user == null) return RedirectToAction(nameof(Login));

            var result = await _userManager.ChangePasswordAsync(user, model.CurrentPassword, model.NewPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    var field = error.Code == "PasswordMismatch" ? nameof(model.CurrentPassword) : nameof(model.NewPassword);
                    ModelState.AddModelError(field, IdentityErrorTranslator.Translate(error));
                }
                return View(model);
            }

            // Hasło ustawione przez użytkownika - zdjęcie blokady i odświeżenie ciasteczka (bez znacznika)
            user.MustChangePassword = false;
            await _userManager.UpdateAsync(user);
            await _signInManager.RefreshSignInAsync(user);

            TempData["Success"] = "Hasło zostało zmienione.";
            return RedirectAfterLogin(user, returnUrl);
        }

        [AllowAnonymous]
        public IActionResult AccessDenied() => View();

        // Przekierowanie po zalogowaniu: adres lokalny (ochrona przed Open Redirect) albo strona startowa roli
        private IActionResult RedirectAfterLogin(AppUser user, string returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            // Strona startowa zależy od roli - rozstrzyga ją HomeController (technolog -> trendy)
            return RedirectToAction("Index", "Home");
        }
    }
}
