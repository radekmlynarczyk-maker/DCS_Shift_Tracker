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
    [Authorize] // dostęp wyłącznie po zalogowaniu
    public class ShiftLogController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ShiftLogController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Operator ma dostęp tylko do własnych wpisów, Admin do wszystkich (ochrona przed IDOR)
        private bool CanAccess(ShiftLog log) => log.UserId == CurrentUserId || User.IsInRole("Admin");

        private async Task<IEnumerable<SelectListItem>> GetAreasAsync(int? selected = null)
        {
            return await _context.ProcessAreas
                .Where(a => a.IsActive || a.Id == selected)
                .OrderBy(a => a.Name)
                .Select(a => new SelectListItem { Value = a.Id.ToString(), Text = a.Name })
                .ToListAsync();
        }

        // GET: /ShiftLog  - tablica bieżącej zmiany
        public async Task<IActionResult> Index(string filter)
        {
            var uid = CurrentUserId;
            var shiftStart = ShiftHelper.GetShiftStart(DateTime.Now);

            var query = _context.ShiftLogs.Include(s => s.Area).Where(s => s.UserId == uid);

            // Domyślnie: wpisy bieżącej zmiany + niezwrócone parametry z poprzednich zmian
            if (filter == "history")
                query = query.Where(s => s.CreatedAt < shiftStart && !(s.RequiresRevert && !s.IsReverted));
            else
                query = query.Where(s => s.CreatedAt >= shiftStart || (s.RequiresRevert && !s.IsReverted));

            var items = await query.OrderByDescending(s => s.CreatedAt).ToListAsync();

            // Liczniki zawsze dotyczą aktywnej zmiany
            var pending = await _context.ShiftLogs
                .CountAsync(s => s.UserId == uid && s.RequiresRevert && !s.IsReverted);

            if (filter == "revert")
                items = items.Where(s => s.RequiresRevert && !s.IsReverted).ToList();

            var vm = new ShiftBoardViewModel
            {
                Filter = filter,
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
            if (!ParameterTypes.All.Contains(input.ParameterType))
                ModelState.AddModelError(nameof(input.ParameterType), "Niedozwolony rodzaj parametru.");

            if (input.AreaId.HasValue && !await _context.ProcessAreas.AnyAsync(a => a.Id == input.AreaId))
                ModelState.AddModelError(nameof(input.AreaId), "Wybrany obszar nie istnieje.");

            if (!ModelState.IsValid)
            {
                TempData["Error"] = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return RedirectToAction(nameof(Index));
            }

            var now = DateTime.Now;
            var log = new ShiftLog
            {
                TagName = input.TagName.Trim().ToUpperInvariant(),
                ParameterType = input.ParameterType,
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

            _context.ShiftLogs.Add(log);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Zapisano: {log.TagName} {log.ParameterType} {log.OldValue} → {log.NewValue}";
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

            if (!ParameterTypes.All.Contains(input.ParameterType))
                ModelState.AddModelError(nameof(input.ParameterType), "Niedozwolony rodzaj parametru.");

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

            log.IsReverted = true;
            log.RevertedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{log.TagName} {log.ParameterType} oznaczono jako przywrócone do {log.OldValue}.";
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
                           (s.CreatedAt >= shiftStart || (s.RequiresRevert && !s.IsReverted)))
                .OrderBy(s => s.CreatedAt)
                .ToListAsync();

            var pending = logs.Where(s => s.RequiresRevert && !s.IsReverted).ToList();
            var reverted = logs.Where(s => s.IsReverted && s.CreatedAt >= shiftStart).ToList();
            var permanent = logs.Where(s => !s.RequiresRevert && s.CreatedAt >= shiftStart).ToList();

            var sb = new StringBuilder();
            sb.AppendLine($"ZDANIE ZMIANY - {ShiftHelper.GetShiftName(now)} - {User.Identity.Name} - {now:dd.MM.yyyy HH:mm}");
            sb.AppendLine();
            sb.AppendLine($"DO PRZYWROCENIA ({pending.Count}):");
            foreach (var p in pending)
                sb.AppendLine($"- {p.TagName} {p.ParameterType}: {p.OldValue} -> {p.NewValue} {p.Unit} (wrocic do {p.OldValue}) [{p.CreatedAt:HH:mm}]");
            if (pending.Count == 0) sb.AppendLine("- brak");
            sb.AppendLine();
            sb.AppendLine($"ZMIANY TRWALE ({permanent.Count}):");
            foreach (var p in permanent)
                sb.AppendLine($"- {p.TagName} {p.ParameterType}: {p.OldValue} -> {p.NewValue} {p.Unit} [{p.CreatedAt:HH:mm}]");
            if (permanent.Count == 0) sb.AppendLine("- brak");
            sb.AppendLine();
            sb.AppendLine($"PRZYWROCONE W TRAKCIE ZMIANY ({reverted.Count}):");
            foreach (var p in reverted)
                sb.AppendLine($"- {p.TagName} {p.ParameterType}: wrocono do {p.OldValue} [{p.RevertedAt:HH:mm}]");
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
