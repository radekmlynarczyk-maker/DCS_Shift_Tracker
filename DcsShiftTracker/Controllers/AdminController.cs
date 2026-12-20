using DcsShiftTracker.Data;
using DcsShiftTracker.Models;
using DcsShiftTracker.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DcsShiftTracker.Controllers
{
    /// <summary>
    /// Panel administratora (Mistrz Zmiany): historia wszystkich wpisów oraz konta operatorów.
    /// </summary>
    // Historia wpisów: administrator i technolog; zarządzanie kontami (akcje niżej) tylko administrator
    [Authorize(Roles = "Admin,Technolog")]
    public class AdminController : Controller
    {
        // Maksymalna liczba wierszy historii na jednej stronie (ochrona przed bardzo dużymi zapytaniami)
        private const int HistoryLimit = 300;

        // Role, które administrator może nadać (whitelist po stronie serwera)
        private static readonly string[] AllowedRoles = { "Operator", "Technolog", "Admin" };

        private readonly ApplicationDbContext _context;
        private readonly UserManager<AppUser> _userManager;

        public AdminController(ApplicationDbContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Admin  - domyślnie historia wpisów
        public IActionResult Index() => RedirectToAction(nameof(History));

        // GET: /Admin/History?Tag=...&Param=...&Operator=...&Status=...
        // Historia audytu wszystkich wpisów (tylko odczyt) z filtrowaniem
        [HttpGet]
        public async Task<IActionResult> History(AdminHistoryViewModel filter)
        {
            var query = _context.ShiftLogs
                .AsNoTracking()
                .Include(s => s.User)
                .Include(s => s.Area)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.Tag))
            {
                filter.Tag = filter.Tag.Trim().ToUpperInvariant();
                query = query.Where(s => s.TagName.Contains(filter.Tag));
            }

            if (!string.IsNullOrWhiteSpace(filter.Param))
            {
                if (ParameterTypes.All.Contains(filter.Param))
                    query = query.Where(s => s.ParameterType == filter.Param);
                else
                    filter.Param = null;      // wartość spoza listy jest ignorowana
            }

            if (!string.IsNullOrWhiteSpace(filter.Operator))
                query = query.Where(s => s.UserId == filter.Operator);

            switch (filter.Status)
            {
                case "pending":   // tymczasowe, jeszcze nieprzywrócone
                    query = query.Where(s => s.RequiresRevert && !s.IsReverted && !s.IsSuperseded);
                    break;
                case "reverted":  // przywrócone
                    query = query.Where(s => s.IsReverted);
                    break;
                case "permanent": // zmiany trwałe
                    query = query.Where(s => !s.RequiresRevert);
                    break;
                default:
                    filter.Status = null;
                    break;
            }

            ViewBag.TotalCount = await query.CountAsync();
            ViewBag.Limit = HistoryLimit;

            filter.Items = await query
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .Take(HistoryLimit)
                .ToListAsync();

            ViewBag.Operators = await GetOperatorsAsync(filter.Operator);
            ViewBag.Params = ParameterTypes.All
                .Select(p => new SelectListItem { Value = p, Text = p, Selected = p == filter.Param })
                .ToList();

            return View(filter);
        }

        // GET: /Admin/Users  - lista kont z rolami i liczbą wpisów
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Users()
        {
            var users = await _userManager.Users
                .OrderBy(u => u.UserName)
                .ToListAsync();

            var counts = (await _context.ShiftLogs
                    .GroupBy(s => s.UserId)
                    .Select(g => new { UserId = g.Key, Count = g.Count() })
                    .ToListAsync())
                .ToDictionary(x => x.UserId, x => x.Count);

            var items = new List<UserListItem>();
            foreach (var user in users)
            {
                var roles = await _userManager.GetRolesAsync(user);
                items.Add(new UserListItem
                {
                    Id = user.Id,
                    UserName = user.UserName,
                    FullName = user.FullName,
                    ConsoleNumber = user.ConsoleNumber,
                    Roles = string.Join(", ", roles),
                    LogCount = counts.TryGetValue(user.Id, out var count) ? count : 0
                });
            }

            return View(items);
        }

        // GET: /Admin/CreateUser
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult CreateUser()
        {
            ViewBag.Roles = GetRoleItems("Operator");
            return View(new RegisterViewModel());
        }

        // POST: /Admin/CreateUser  - zakładanie konta operatora (rejestracja otwarta jest wyłączona)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateUser(RegisterViewModel model)
        {
            if (!AllowedRoles.Contains(model.Role))
                ModelState.AddModelError(nameof(model.Role), "Niedozwolona rola.");

            if (!ModelState.IsValid)
            {
                ViewBag.Roles = GetRoleItems(model.Role);
                return View(model);
            }

            var userName = model.UserName.Trim();
            var user = new AppUser
            {
                UserName = userName,
                Email = userName + "@dcs.local",
                EmailConfirmed = true,
                FullName = model.FullName.Trim(),
                ConsoleNumber = string.IsNullOrWhiteSpace(model.ConsoleNumber) ? null : model.ConsoleNumber.Trim()
            };

            var result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                // Wszystkie niespełnione wymagania hasła w jednym komunikacie (pole pokazuje jeden błąd)
                var passwordErrors = result.Errors
                    .Where(e => e.Code.StartsWith("Password"))
                    .Select(TranslateError)
                    .ToList();
                if (passwordErrors.Count > 0)
                    ModelState.AddModelError(nameof(model.Password), string.Join(" ", passwordErrors));

                foreach (var error in result.Errors.Where(e => !e.Code.StartsWith("Password")))
                {
                    var field = error.Code.Contains("UserName") ? nameof(model.UserName) : string.Empty;
                    ModelState.AddModelError(field, TranslateError(error));
                }

                ViewBag.Roles = GetRoleItems(model.Role);
                return View(model);
            }

            var roleResult = await _userManager.AddToRoleAsync(user, model.Role);
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);   // nie zostawiamy konta bez roli
                ModelState.AddModelError(string.Empty, "Nie udało się przypisać roli. Konto nie zostało utworzone.");
                ViewBag.Roles = GetRoleItems(model.Role);
                return View(model);
            }

            TempData["Success"] = $"Utworzono konto {user.UserName} ({model.Role}).";
            return RedirectToAction(nameof(Users));
        }

        private async Task<List<SelectListItem>> GetOperatorsAsync(string selected)
        {
            var users = await _userManager.Users
                .OrderBy(u => u.FullName)
                .ToListAsync();

            return users
                .Select(u => new SelectListItem
                {
                    Value = u.Id,
                    Text = $"{u.FullName} ({u.UserName})",
                    Selected = u.Id == selected
                })
                .ToList();
        }

        private static List<SelectListItem> GetRoleItems(string selected) =>
            AllowedRoles
                .Select(r => new SelectListItem { Value = r, Text = r, Selected = r == selected })
                .ToList();

        // Polskie komunikaty dla najczęstszych błędów ASP.NET Core Identity
        private static string TranslateError(IdentityError error) => error.Code switch
        {
            "DuplicateUserName" => "Login jest już zajęty.",
            "InvalidUserName" => "Login zawiera niedozwolone znaki.",
            "PasswordTooShort" => "Hasło jest za krótkie.",
            "PasswordRequiresDigit" => "Hasło musi zawierać cyfrę.",
            "PasswordRequiresUpper" => "Hasło musi zawierać wielką literę.",
            "PasswordRequiresLower" => "Hasło musi zawierać małą literę.",
            "PasswordRequiresNonAlphanumeric" => "Hasło musi zawierać znak specjalny (np. ! # @).",
            "PasswordRequiresUniqueChars" => "Hasło musi zawierać więcej różnych znaków.",
            _ => error.Description
        };
    }
}
