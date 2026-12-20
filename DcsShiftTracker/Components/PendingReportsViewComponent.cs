using DcsShiftTracker.Data;
using DcsShiftTracker.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DcsShiftTracker.Components
{
    /// <summary>Licznik raportów oczekujących na zatwierdzenie (w menu administratora).</summary>
    public class PendingReportsViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public PendingReportsViewComponent(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            if (!User.IsInRole("Admin"))
                return Content(string.Empty);

            var count = await _context.HandoverReports.CountAsync(r => r.Status == ReportStatus.Submitted);
            return View(count);
        }
    }
}
