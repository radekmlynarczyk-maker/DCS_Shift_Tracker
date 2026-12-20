namespace DcsShiftTracker.Models.ViewModels
{
    /// <summary>Archiwum raportów zdania zmiany z filtrami i stronicowaniem.</summary>
    public class ReportListViewModel
    {
        public const int PageSize = 20;

        // Filtry (przekazywane w adresie strony - GET)
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public string Shift { get; set; }        // Dzienna / Nocna
        public string Operator { get; set; }     // Id użytkownika
        public string Brigade { get; set; }
        public string Status { get; set; }       // Submitted / Approved / Returned
        public bool Mine { get; set; }           // tylko moje raporty
        public int Page { get; set; } = 1;

        public int TotalCount { get; set; }
        public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
        public IEnumerable<HandoverReport> Items { get; set; } = Enumerable.Empty<HandoverReport>();
    }
}
