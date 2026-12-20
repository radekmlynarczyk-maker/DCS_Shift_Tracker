using System.Security.Claims;
using DcsShiftTracker.Data;
using DcsShiftTracker.Models;
using DcsShiftTracker.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DcsShiftTracker.Controllers
{
    /// <summary>
    /// Archiwum raportów zdania zmiany. Przeglądanie: każdy zalogowany (wgląd w pracę innych zmian, tylko odczyt).
    /// Zatwierdzanie i odsyłanie do poprawy: administrator (przełożony zmiany).
    /// </summary>
    [Authorize]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReportsController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        // GET: /Reports  - archiwum z filtrami
        [HttpGet]
        public async Task<IActionResult> Index(ReportListViewModel filter)
        {
            var query = _context.HandoverReports.AsNoTracking()
                .Include(r => r.User)
                .Include(r => r.Reviewer)
                .AsQueryable();

            if (filter.Mine)
                query = query.Where(r => r.UserId == CurrentUserId);
            else if (!string.IsNullOrWhiteSpace(filter.Operator))
                query = query.Where(r => r.UserId == filter.Operator);

            if (filter.From.HasValue)
                query = query.Where(r => r.ShiftStart >= filter.From.Value.Date);
            if (filter.To.HasValue)
                query = query.Where(r => r.ShiftStart < filter.To.Value.Date.AddDays(1));   // cały dzień "do"

            if (filter.Shift == ShiftHelper.Day || filter.Shift == ShiftHelper.Night)
                query = query.Where(r => r.ShiftType == filter.Shift);
            else
                filter.Shift = null;

            if (Brigades.IsValid(filter.Brigade))
                query = query.Where(r => r.Brigade == filter.Brigade);
            else
                filter.Brigade = null;

            if (Enum.TryParse<ReportStatus>(filter.Status, out var status))
                query = query.Where(r => r.Status == status);
            else
                filter.Status = null;

            filter.TotalCount = await query.CountAsync();
            filter.Page = Math.Clamp(filter.Page, 1, filter.TotalPages);
            filter.Items = await query
                .OrderByDescending(r => r.ShiftStart)
                .ThenBy(r => r.User.UserName)
                .Skip((filter.Page - 1) * ReportListViewModel.PageSize)
                .Take(ReportListViewModel.PageSize)
                .ToListAsync();

            ViewBag.Operators = await _context.Users.AsNoTracking()
                .OrderBy(u => u.FullName)
                .Select(u => new SelectListItem { Value = u.Id, Text = u.FullName + " (" + u.UserName + ")", Selected = u.Id == filter.Operator })
                .ToListAsync();

            return View(filter);
        }

        // GET: /Reports/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var report = await _context.HandoverReports.AsNoTracking()
                .Include(r => r.User)
                .Include(r => r.Reviewer)
                .FirstOrDefaultAsync(r => r.Id == id);
            if (report == null) return NotFound();

            ViewBag.CanReview = User.IsInRole("Admin") && report.Status == ReportStatus.Submitted && report.UserId != CurrentUserId;
            ViewBag.IsOwnSubmitted = User.IsInRole("Admin") && report.Status == ReportStatus.Submitted && report.UserId == CurrentUserId;
            return View(report);
        }

        // POST: /Reports/Approve/5  - zatwierdzenie raportu (blokuje edycję wpisów tej zmiany)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Approve(int id, string comment)
        {
            var report = await _context.HandoverReports.FindAsync(id);
            var error = CheckReviewable(report, comment);
            if (error != null) return error;

            report.Status = ReportStatus.Approved;
            report.ReviewerId = CurrentUserId;
            report.ReviewedAt = DateTime.Now;
            report.ReviewComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
            await _context.SaveChangesAsync();

            TempData["Success"] = "Raport zatwierdzony. Wpisy tej zmiany zostały zablokowane do edycji.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: /Reports/Return/5  - odesłanie do poprawy (komentarz obowiązkowy)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Return(int id, string comment)
        {
            var report = await _context.HandoverReports.FindAsync(id);
            if (string.IsNullOrWhiteSpace(comment) || comment.Trim().Length < 3)
            {
                TempData["Error"] = "Przy odsyłaniu do poprawy wpisz komentarz - co trzeba poprawić.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var error = CheckReviewable(report, comment);
            if (error != null) return error;

            report.Status = ReportStatus.Returned;
            report.ReviewerId = CurrentUserId;
            report.ReviewedAt = DateTime.Now;
            report.ReviewComment = comment.Trim();
            await _context.SaveChangesAsync();

            TempData["Success"] = "Raport odesłano do poprawy.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Wspólne warunki decyzji: raport istnieje, czeka na decyzję i nie jest własnym raportem przełożonego
        private IActionResult CheckReviewable(HandoverReport report, string comment)
        {
            if (report == null) return NotFound();

            if (comment?.Length > 500)
            {
                TempData["Error"] = "Komentarz może mieć maksymalnie 500 znaków.";
                return RedirectToAction(nameof(Details), new { id = report.Id });
            }
            if (report.Status != ReportStatus.Submitted)
            {
                TempData["Error"] = "Decyzja w sprawie tego raportu została już podjęta.";
                return RedirectToAction(nameof(Details), new { id = report.Id });
            }
            if (report.UserId == CurrentUserId)
            {
                TempData["Error"] = "Nie można zatwierdzić własnego raportu - decyzję podejmuje inny przełożony.";
                return RedirectToAction(nameof(Details), new { id = report.Id });
            }
            return null;
        }
    }
}
