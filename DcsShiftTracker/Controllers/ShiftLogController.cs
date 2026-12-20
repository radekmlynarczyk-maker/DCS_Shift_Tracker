using System.Security.Claims;
using System.Text;
using DcsShiftTracker.Data;
using DcsShiftTracker.Models;
using DcsShiftTracker.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DcsShiftTracker.Controllers
{
    [Authorize(Roles = "Operator,Admin")] // wpisy prowadzą operatorzy (technolog ma tylko podgląd historii i trendów)
    public class ShiftLogController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ShiftLogController(ApplicationDbContext context)
        {
            _context = context;
        }

        private const string ViewModeCookie = "dcs.viewMode";

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Operator ma dostęp tylko do własnych wpisów, Admin do wszystkich (ochrona przed IDOR)
        private bool CanAccess(ShiftLog log) => log.UserId == CurrentUserId || User.IsInRole("Admin");

        // Wspólne reguły wartości dla dodawania i edycji: MODE z listy trybów, parametry liczbowe jako liczby
        private void ValidateValues(ShiftLogInputModel input)
        {
            if (!ParameterTypes.All.Contains(input.ParameterType))
            {
                ModelState.AddModelError(nameof(input.ParameterType), "Niedozwolony rodzaj parametru.");
                return;
            }

            var oldError = ParameterTypes.NormalizeValue(input.ParameterType, input.OldValue, out var oldValue);
            var newError = ParameterTypes.NormalizeValue(input.ParameterType, input.NewValue, out var newValue);
            if (oldError != null) ModelState.AddModelError(nameof(input.OldValue), "Wartość PRZED: " + oldError);
            if (newError != null) ModelState.AddModelError(nameof(input.NewValue), "Wartość PO: " + newError);
            if (oldError != null || newError != null) return;

            if (oldValue == newValue)
                ModelState.AddModelError(nameof(input.NewValue), "Nowa wartość jest taka sama jak wartość przed zmianą.");

            input.OldValue = oldValue;
            input.NewValue = newValue;
            if (ParameterTypes.IsMode(input.ParameterType))
                input.Unit = null;                      // tryb pracy nie ma jednostki
        }

        private async Task<IEnumerable<SelectListItem>> GetAreasAsync(int? selected = null)
        {
            return await _context.ProcessAreas
                .Where(a => a.IsActive || a.Id == selected)
                .OrderBy(a => a.Name)
                .Select(a => new SelectListItem { Value = a.Id.ToString(), Text = a.Name })
                .ToListAsync();
        }

        // GET: /ShiftLog  - tablica bieżącej zmiany
        public async Task<IActionResult> Index(string filter, string view)
        {
            var uid = CurrentUserId;
            var shiftStart = ShiftHelper.GetShiftStart(DateTime.Now);

            // Tryb widoku (każdy wpis osobno / grupowanie po parametrze) zapamiętany w ciasteczku
            if (view == "list" || view == "group")
                Response.Cookies.Append(ViewModeCookie, view, new CookieOptions
                {
                    Expires = DateTimeOffset.Now.AddYears(1),
                    HttpOnly = true,
                    SameSite = SameSiteMode.Lax,
                    IsEssential = true
                });
            else
                view = Request.Cookies[ViewModeCookie] == "group" ? "group" : "list";

            var query = _context.ShiftLogs.Include(s => s.Area).Where(s => s.UserId == uid);

            // Domyślnie: wpisy bieżącej zmiany + niezwrócone parametry z poprzednich zmian
            // (wpis zastąpiony kontynuacją nie jest już "do przywrócenia" - przejmuje to jego następca)
            if (filter == "history")
                query = query.Where(s => s.CreatedAt < shiftStart &&
                                         !(s.RequiresRevert && !s.IsReverted && !s.IsSuperseded));
            else
                query = query.Where(s => s.CreatedAt >= shiftStart ||
                                         (s.RequiresRevert && !s.IsReverted && !s.IsSuperseded));

            var items = await query.OrderByDescending(s => s.CreatedAt).ToListAsync();

            // Liczniki zawsze dotyczą aktywnej zmiany
            var pending = await _context.ShiftLogs
                .CountAsync(s => s.UserId == uid && s.RequiresRevert && !s.IsReverted && !s.IsSuperseded);

            if (filter == "revert")
                items = items.Where(s => s.IsPending).ToList();

            // Widok grupowany: jedna pozycja na parametr (tag + rodzaj), najnowsze i oczekujące na górze
            var groups = items
                .GroupBy(s => new { s.TagName, s.ParameterType })
                .Select(g => new ShiftLogGroup
                {
                    TagName = g.Key.TagName,
                    ParameterType = g.Key.ParameterType,
                    Items = g.OrderBy(s => s.CreatedAt).ToList(),
                    Latest = g.OrderByDescending(s => s.CreatedAt).First()
                })
                .OrderByDescending(g => g.HasPending)
                .ThenByDescending(g => g.Latest.CreatedAt)
                .ToList();

            var vm = new ShiftBoardViewModel
            {
                Filter = filter,
                ViewMode = view,
                Groups = groups,
                ShiftName = ShiftHelper.GetShiftName(DateTime.Now),
                ShiftStart = shiftStart,
                Items = items,
                TotalCount = items.Count,
                PendingCount = pending,
                Areas = await GetAreasAsync()
            };
            return View(vm);
        }

        // POST: /ShiftLog/Create  - szybkie dodanie nastawy
        [HttpPost]
        [ValidateAntiForgeryToken] // ochrona CSRF
        public async Task<IActionResult> Create(ShiftLogInputModel input)
        {

            if (input.AreaId.HasValue && !await _context.ProcessAreas.AnyAsync(a => a.Id == input.AreaId))
                ModelState.AddModelError(nameof(input.AreaId), "Wybrany obszar nie istnieje.");

            // Kontynuacja: kolejna zmiana tego samego parametru, wpis poprzedni musi być aktywny i własny
            ShiftLog previous = null;
            if (input.PreviousLogId.HasValue)
            {
                previous = await _context.ShiftLogs.FindAsync(input.PreviousLogId.Value);
                if (previous == null || previous.UserId != CurrentUserId)
                    ModelState.AddModelError(nameof(input.PreviousLogId), "Nie znaleziono wpisu do kontynuacji.");
                else if (previous.IsSuperseded)
                    ModelState.AddModelError(nameof(input.PreviousLogId), "Ten wpis ma już kontynuację - kontynuuj ostatni wpis w łańcuchu.");
                else if (previous.IsReverted)
                    ModelState.AddModelError(nameof(input.PreviousLogId), "Parametr został już przywrócony - dodaj nowy wpis.");
                else
                    input.ParameterType = previous.ParameterType;   // kontynuacja dotyczy tego samego parametru
            }

            ValidateValues(input);

            if (!ModelState.IsValid)
            {
                TempData["Error"] = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return RedirectToAction(nameof(Index));
            }

            var now = DateTime.Now;
            var log = new ShiftLog
            {
                // przy kontynuacji tag i parametr pochodzą z poprzedniego wpisu
                TagName = previous?.TagName ?? input.TagName.Trim().ToUpperInvariant(),
                ParameterType = previous?.ParameterType ?? input.ParameterType,
                OldValue = input.OldValue.Trim(),
                NewValue = input.NewValue.Trim(),
                Unit = input.Unit?.Trim(),
                Note = input.Note?.Trim(),
                AreaId = input.AreaId,
                RequiresRevert = input.RequiresRevert,
                IsReverted = false,
                CreatedAt = now,
                ShiftType = ShiftHelper.GetShiftName(now),
                UserId = CurrentUserId        // ustawiane po stronie serwera
            };

            if (previous != null)
            {
                log.PreviousLogId = previous.Id;
                log.BaseValue = previous.RevertTo;   // wartość sprzed pierwszej zmiany w łańcuchu
                log.AreaId ??= previous.AreaId;
                previous.IsSuperseded = true;        // obowiązek przywrócenia przechodzi na nowy wpis
            }

            _context.ShiftLogs.Add(log);
            await _context.SaveChangesAsync();

            TempData["Success"] = previous == null
                ? $"Zapisano: {log.TagName} {log.ParameterType} {log.OldValue} → {log.NewValue}"
                : $"Zapisano kontynuację: {log.TagName} {log.ParameterType} {log.OldValue} → {log.NewValue} (wartość bazowa {log.BaseValue})";
            return RedirectToAction(nameof(Index));
        }

        // GET: /ShiftLog/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var log = await _context.ShiftLogs.FindAsync(id);
            if (log == null) return NotFound();
            if (!CanAccess(log)) return Forbid();

            ViewBag.Areas = await GetAreasAsync(log.AreaId);
            return View(new ShiftLogInputModel
            {
                Id = log.Id, TagName = log.TagName, ParameterType = log.ParameterType,
                OldValue = log.OldValue, NewValue = log.NewValue, Unit = log.Unit,
                Note = log.Note, AreaId = log.AreaId, RequiresRevert = log.RequiresRevert
            });
        }

        // POST: /ShiftLog/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ShiftLogInputModel input)
        {
            if (id != input.Id) return NotFound();
            var log = await _context.ShiftLogs.FindAsync(id);
            if (log == null) return NotFound();
            if (!CanAccess(log)) return Forbid();

            ValidateValues(input);

            if (!ModelState.IsValid)
            {
                ViewBag.Areas = await GetAreasAsync(log.AreaId);
                return View(input);
            }

            log.TagName = input.TagName.Trim().ToUpperInvariant();
            log.ParameterType = input.ParameterType;
            log.OldValue = input.OldValue.Trim();
            log.NewValue = input.NewValue.Trim();
            log.Unit = input.Unit?.Trim();
            log.Note = input.Note?.Trim();
            log.AreaId = input.AreaId;
            log.RequiresRevert = input.RequiresRevert;

            await _context.SaveChangesAsync();
            TempData["Success"] = "Wpis został zaktualizowany.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /ShiftLog/Revert/5  - jedno kliknięcie "przywrócono"
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Revert(int id)
        {
            var log = await _context.ShiftLogs.FindAsync(id);
            if (log == null) return NotFound();
            if (!CanAccess(log)) return Forbid();

            if (log.IsSuperseded)
            {
                TempData["Error"] = "Ten wpis ma kontynuację - przywróć ostatni wpis w łańcuchu.";
                return RedirectToAction(nameof(Index));
            }

            log.IsReverted = true;
            log.RevertedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{log.TagName} {log.ParameterType} oznaczono jako przywrócone do {log.RevertTo}.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /ShiftLog/Delete/5
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var log = await _context.ShiftLogs.Include(s => s.Area).FirstOrDefaultAsync(s => s.Id == id);
            if (log == null) return NotFound();
            if (!CanAccess(log)) return Forbid();
            return View(log);
        }

        // POST: /ShiftLog/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var log = await _context.ShiftLogs.FindAsync(id);
            if (log == null) return NotFound();
            if (!CanAccess(log)) return Forbid();

            // Porządkowanie łańcucha kontynuacji (relacja zwrotna nie ma kaskady w bazie)
            var next = await _context.ShiftLogs.FirstOrDefaultAsync(s => s.PreviousLogId == log.Id);
            if (next != null)
            {
                next.PreviousLogId = log.PreviousLogId;          // następnik przejmuje poprzednika
            }
            else if (log.PreviousLogId.HasValue)
            {
                // usuwany jest ostatni wpis łańcucha - poprzedni wpis znów staje się aktywny
                var prev = await _context.ShiftLogs.FindAsync(log.PreviousLogId.Value);
                if (prev != null)
                {
                    prev.IsSuperseded = false;
                    if (log.IsReverted)
                    {
                        prev.IsReverted = true;
                        prev.RevertedAt = log.RevertedAt;
                    }
                }
            }

            _context.ShiftLogs.Remove(log);
            await _context.SaveChangesAsync();
            TempData["Success"] = "Wpis został usunięty.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /ShiftLog/Handover  - raport zdania zmiany
        public async Task<IActionResult> Handover()
        {
            var uid = CurrentUserId;
            var now = DateTime.Now;
            var shiftStart = ShiftHelper.GetShiftStart(now);

            var logs = await _context.ShiftLogs.Include(s => s.Area)
                .Where(s => s.UserId == uid &&
                           (s.CreatedAt >= shiftStart || (s.RequiresRevert && !s.IsReverted && !s.IsSuperseded)))
                .OrderBy(s => s.CreatedAt)
                .ToListAsync();

            var pending = logs.Where(s => s.IsPending).ToList();
            var reverted = logs.Where(s => s.IsReverted && s.CreatedAt >= shiftStart).ToList();
            var permanent = logs.Where(s => !s.RequiresRevert && s.CreatedAt >= shiftStart).ToList();

            var sb = new StringBuilder();
            sb.AppendLine($"ZDANIE ZMIANY - {ShiftHelper.GetShiftName(now)} - {User.Identity.Name} - {now:dd.MM.yyyy HH:mm}");
            sb.AppendLine();
            sb.AppendLine($"DO PRZYWROCENIA ({pending.Count}):");
            foreach (var p in pending)
                sb.AppendLine($"- {p.TagName} {p.ParameterType}: {p.RevertTo} -> {p.NewValue} {p.Unit} (wrocic do {p.RevertTo}) [{p.CreatedAt:HH:mm}]");
            if (pending.Count == 0) sb.AppendLine("- brak");
            sb.AppendLine();
            sb.AppendLine($"ZMIANY TRWALE ({permanent.Count}):");
            foreach (var p in permanent)
                sb.AppendLine($"- {p.TagName} {p.ParameterType}: {p.OldValue} -> {p.NewValue} {p.Unit} [{p.CreatedAt:HH:mm}]");
            if (permanent.Count == 0) sb.AppendLine("- brak");
            sb.AppendLine();
            sb.AppendLine($"PRZYWROCONE W TRAKCIE ZMIANY ({reverted.Count}):");
            foreach (var p in reverted)
                sb.AppendLine($"- {p.TagName} {p.ParameterType}: wrocono do {p.RevertTo} [{p.RevertedAt:HH:mm}]");
            if (reverted.Count == 0) sb.AppendLine("- brak");

            var vm = new HandoverViewModel
            {
                ShiftName = ShiftHelper.GetShiftName(now),
                OperatorName = User.Identity.Name,
                ShiftStart = shiftStart,
                GeneratedAt = now,
                TotalChangesCount = logs.Count,
                PendingReverts = pending,
                RevertedThisShift = reverted,
                PermanentChanges = permanent,
                SummaryText = sb.ToString()
            };
            return View(vm);
        }
    }
}
