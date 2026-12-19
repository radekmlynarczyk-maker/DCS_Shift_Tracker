using Microsoft.AspNetCore.Mvc.Rendering;

namespace DcsShiftTracker.Models.ViewModels
{
    /// <summary>Dane widoku "Moja zmiana" (tablica bieżącej zmiany).</summary>
    public class ShiftBoardViewModel
    {
        public string Filter { get; set; }
        /// <summary>Tryb widoku: "list" (każdy wpis osobno) lub "group" (zgrupowane po parametrze).</summary>
        public string ViewMode { get; set; } = "list";
        public IEnumerable<ShiftLogGroup> Groups { get; set; } = Enumerable.Empty<ShiftLogGroup>();
        public string ShiftName { get; set; }
        public DateTime ShiftStart { get; set; }
        public int TotalCount { get; set; }
        public int PendingCount { get; set; }
        public IEnumerable<ShiftLog> Items { get; set; }
        public IEnumerable<SelectListItem> Areas { get; set; }
        public ShiftLogInputModel Input { get; set; } = new ShiftLogInputModel();
    }

    /// <summary>Grupa wpisów dotyczących jednego parametru (tag + rodzaj parametru).</summary>
    public class ShiftLogGroup
    {
        public string TagName { get; set; }
        public string ParameterType { get; set; }
        public ShiftLog Latest { get; set; }
        public List<ShiftLog> Items { get; set; } = new();
        public bool HasPending => Items.Any(i => i.IsPending);
    }
}
