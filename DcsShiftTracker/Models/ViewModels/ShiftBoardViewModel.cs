using Microsoft.AspNetCore.Mvc.Rendering;

namespace DcsShiftTracker.Models.ViewModels
{
    /// <summary>Dane widoku "Moja zmiana" (tablica bieżącej zmiany).</summary>
    public class ShiftBoardViewModel
    {
        public string Filter { get; set; }
        public string ShiftName { get; set; }
        public DateTime ShiftStart { get; set; }
        public int TotalCount { get; set; }
        public int PendingCount { get; set; }
        public IEnumerable<ShiftLog> Items { get; set; }
        public IEnumerable<SelectListItem> Areas { get; set; }
        public ShiftLogInputModel Input { get; set; } = new ShiftLogInputModel();
    }
}
