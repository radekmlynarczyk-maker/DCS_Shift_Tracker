using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DcsShiftTracker.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        // GET: /  - strona startowa kieruje od razu do pracy (lub do logowania)
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                // Technolog (bez roli operatora/administratora) zaczyna od trendów
                if (User.IsInRole("Technolog") && !User.IsInRole("Operator") && !User.IsInRole("Admin"))
                    return RedirectToAction("Index", "Trend");
                return RedirectToAction("Index", "ShiftLog");
            }

            return RedirectToAction("Login", "Account");
        }

        // Strona błędu w środowisku produkcyjnym - bez szczegółów technicznych dla użytkownika
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            ViewData["RequestId"] = HttpContext.TraceIdentifier;
            return View();
        }
    }
}
