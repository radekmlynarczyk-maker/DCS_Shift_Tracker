using DcsShiftTracker.Data;
using DcsShiftTracker.Models;
using DcsShiftTracker.Models.ViewModels;
using DcsShiftTracker.Services;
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

            // Okres (cały dzień "do"), zmiana, obszar i brygada operatora
            if (filter.From.HasValue)
                query = query.Where(s => s.CreatedAt >= filter.From.Value.Date);
            if (filter.To.HasValue)
                query = query.Where(s => s.CreatedAt < filter.To.Value.Date.AddDays(1));

            if (filter.Shift == ShiftHelper.Day || filter.Shift == ShiftHelper.Night)
                query = query.Where(s => s.ShiftType == filter.Shift);
            else
                filter.Shift = null;

            if (filter.AreaId.HasValue)
                query = query.Where(s => s.AreaId == filter.AreaId);

            if (Brigades.IsValid(filter.Brigade))
                query = query.Where(s => s.User.Brigade == filter.Brigade);
            else
                filter.Brigade = null;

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

            // Stronicowanie zamiast stałego limitu - dostęp do całej historii
            filter.TotalCount = await query.CountAsync();
            filter.Page = Math.Clamp(filter.Page, 1, filter.TotalPages);
            filter.Items = await query
                .OrderByDescending(s => s.CreatedAt)
                .ThenByDescending(s => s.Id)
                .Skip((filter.Page - 1) * AdminHistoryViewModel.PageSize)
                .Take(AdminHistoryViewModel.PageSize)
                .ToListAsync();

            ViewBag.Areas = await _context.ProcessAreas.AsNoTracking()
                .OrderBy(a => a.Name)
                .Select(a => new SelectListItem { Value = a.Id.ToString(), Text = a.Name, Selected = a.Id == filter.AreaId })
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

            var currentUserId = _userManager.GetUserId(User);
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
                    Brigade = user.Brigade,
                    Roles = string.Join(", ", roles),
                    LogCount = counts.TryGetValue(user.Id, out var count) ? count : 0,
                    MustChangePassword = user.MustChangePassword,
                    IsCurrentUser = user.Id == currentUserId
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

            if (!string.IsNullOrEmpty(model.Brigade) && !Brigades.IsValid(model.Brigade))
                ModelState.AddModelError(nameof(model.Brigade), "Niedozwolona brygada.");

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
                ConsoleNumber = string.IsNullOrWhiteSpace(model.ConsoleNumber) ? null : model.ConsoleNumber.Trim(),
                Brigade = string.IsNullOrEmpty(model.Brigade) ? null : model.Brigade,
                MustChangePassword = true            // przy pierwszym logowaniu obowiązkowa zmiana hasła
            };

            // Hasło nie jest wpisywane przez administratora - system losuje hasło tymczasowe
            var temporaryPassword = PasswordGenerator.Generate();
            var result = await _userManager.CreateAsync(user, temporaryPassword);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    var field = error.Code.Contains("UserName") ? nameof(model.UserName) : string.Empty;
                    ModelState.AddModelError(field, IdentityErrorTranslator.Translate(error));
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

            return ShowTemporaryPassword(user, temporaryPassword, isReset: false);
        }

        // POST: /Admin/SetBrigade/{id}  - przypisanie konta do brygady (lub usunięcie przypisania)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> SetBrigade(string id, string brigade)
        {
            var user = await _userManager.FindByIdAsync(id ?? string.Empty);
            if (user == null) return NotFound();

            if (!string.IsNullOrEmpty(brigade) && !Brigades.IsValid(brigade))
            {
                TempData["Error"] = "Niedozwolona brygada.";
                return RedirectToAction(nameof(Users));
            }

            user.Brigade = string.IsNullOrEmpty(brigade) ? null : brigade;
            await _userManager.UpdateAsync(user);
            TempData["Success"] = user.Brigade == null
                ? $"Usunięto przypisanie {user.UserName} do brygady."
                : $"{user.UserName} przypisano do brygady {user.Brigade}.";
            return RedirectToAction(nameof(Users));
        }

        // POST: /Admin/ResetPassword/{id}  - nowe hasło tymczasowe dla użytkownika, który zapomniał hasła
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ResetPassword(string id)
        {
            var user = await _userManager.FindByIdAsync(id ?? string.Empty);
            if (user == null) return NotFound();

            if (user.Id == _userManager.GetUserId(User))
            {
                TempData["Error"] = "Własne hasło zmień w menu „Zmień hasło”.";
                return RedirectToAction(nameof(Users));
            }

            // Reset tokenem Identity: walidacja nowego hasła i zmiana znacznika bezpieczeństwa w jednej operacji
            // (dotychczasowe sesje użytkownika zostaną unieważnione)
            var temporaryPassword = PasswordGenerator.Generate();
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var result = await _userManager.ResetPasswordAsync(user, token, temporaryPassword);
            if (!result.Succeeded)
            {
                TempData["Error"] = "Nie udało się zresetować hasła: " +
                    string.Join(" ", result.Errors.Select(IdentityErrorTranslator.Translate));
                return RedirectToAction(nameof(Users));
            }

            user.MustChangePassword = true;
            await _userManager.UpdateAsync(user);
            await _userManager.SetLockoutEndDateAsync(user, null);      // odblokowanie po nieudanych logowaniach
            await _userManager.ResetAccessFailedCountAsync(user);

            return ShowTemporaryPassword(user, temporaryPassword, isReset: true);
        }

        // GET: /Admin/TemporaryPassword  - jednorazowe wyświetlenie hasła tymczasowego
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult TemporaryPassword()
        {
            if (TempData["TempPassword"] is not string password)
                return RedirectToAction(nameof(Users));          // hasło pokazywane jest tylko raz

            Response.Headers["Cache-Control"] = "no-store";      // strona z hasłem nie trafia do pamięci podręcznej
            return View(new TemporaryPasswordViewModel
            {
                UserName = TempData["TempPasswordUser"] as string,
                FullName = TempData["TempPasswordName"] as string,
                Password = password,
                IsReset = TempData["TempPasswordReset"] as string == "1"
            });
        }

        // Wzorzec Post/Redirect/Get: hasło przekazywane jednorazowo przez TempData (zaszyfrowane ciasteczko)
        private IActionResult ShowTemporaryPassword(AppUser user, string password, bool isReset)
        {
            TempData["TempPassword"] = password;
            TempData["TempPasswordUser"] = user.UserName;
            TempData["TempPasswordName"] = user.FullName;
            TempData["TempPasswordReset"] = isReset ? "1" : "0";
            return RedirectToAction(nameof(TemporaryPassword));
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
    }
}
