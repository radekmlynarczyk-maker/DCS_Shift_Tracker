using DcsShiftTracker.Data;
using DcsShiftTracker.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DcsShiftTracker.Controllers
{
    /// <summary>
    /// Słownik obszarów procesowych - zarządza wyłącznie administrator.
    /// </summary>
    [Authorize(Roles = "Admin")]
    public class ProcessAreasController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProcessAreasController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /ProcessAreas
        public async Task<IActionResult> Index()
        {
            var areas = await _context.ProcessAreas
                .AsNoTracking()
                .OrderBy(a => a.Name)
                .ToListAsync();

            ViewBag.Counts = await CountLogsAsync();
            return View(areas);
        }

        // GET: /ProcessAreas/Create
        [HttpGet]
        public IActionResult Create() => View(new ProcessArea());

        // POST: /ProcessAreas/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,IsActive")] ProcessArea area)
        {
            area.Name = area.Name?.Trim();

            if (!string.IsNullOrEmpty(area.Name) && await NameExistsAsync(area.Name))
                ModelState.AddModelError(nameof(ProcessArea.Name), "Obszar o takiej nazwie już istnieje.");

            if (!ModelState.IsValid) return View(area);

            _context.ProcessAreas.Add(area);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Dodano obszar {area.Name}.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /ProcessAreas/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var area = await _context.ProcessAreas.FindAsync(id);
            if (area == null) return NotFound();
            return View(area);
        }

        // POST: /ProcessAreas/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,IsActive")] ProcessArea input)
        {
            if (id != input.Id) return NotFound();

            var area = await _context.ProcessAreas.FindAsync(id);
            if (area == null) return NotFound();

            input.Name = input.Name?.Trim();

            if (!string.IsNullOrEmpty(input.Name) && await NameExistsAsync(input.Name, id))
                ModelState.AddModelError(nameof(ProcessArea.Name), "Obszar o takiej nazwie już istnieje.");

            if (!ModelState.IsValid) return View(input);

            // Aktualizacja tylko dozwolonych pól śledzonego obiektu
            area.Name = input.Name;
            area.IsActive = input.IsActive;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Zapisano obszar {area.Name}.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /ProcessAreas/Delete/5
        [HttpGet]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var area = await _context.ProcessAreas.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
            if (area == null) return NotFound();

            ViewBag.LogCount = await _context.ShiftLogs.CountAsync(s => s.AreaId == id);
            return View(area);
        }

        // POST: /ProcessAreas/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var area = await _context.ProcessAreas.FindAsync(id);
            if (area == null) return NotFound();

            // Wpisy zostają w historii - relacja SetNull usuwa tylko powiązanie z obszarem
            _context.ProcessAreas.Remove(area);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Usunięto obszar {area.Name}. Powiązane wpisy pozostały w historii bez obszaru.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> NameExistsAsync(string name, int? excludedId = null)
        {
            var lower = name.ToLower();
            return await _context.ProcessAreas.AnyAsync(a =>
                a.Name.ToLower() == lower && (excludedId == null || a.Id != excludedId));
        }

        private async Task<Dictionary<int, int>> CountLogsAsync()
        {
            var counts = await _context.ShiftLogs
                .Where(s => s.AreaId != null)
                .GroupBy(s => s.AreaId.Value)
                .Select(g => new { AreaId = g.Key, Count = g.Count() })
                .ToListAsync();

            return counts.ToDictionary(x => x.AreaId, x => x.Count);
        }
    }
}
