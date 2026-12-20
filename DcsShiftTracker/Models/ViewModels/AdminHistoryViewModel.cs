namespace DcsShiftTracker.Models.ViewModels
{
    public class AdminHistoryViewModel
    {
        public const int PageSize = 50;

        public string Tag { get; set; }
        public string Param { get; set; }
        public string Operator { get; set; }
        public string Status { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public string Shift { get; set; }        // Dzienna / Nocna
        public int? AreaId { get; set; }
        public string Brigade { get; set; }
        public int Page { get; set; } = 1;

        public int TotalCount { get; set; }
        public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
        public IEnumerable<ShiftLog> Items { get; set; } = Enumerable.Empty<ShiftLog>();
    }

    public class UserListItem
    {
        public string Id { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string ConsoleNumber { get; set; }
        public string Brigade { get; set; }
        public string Roles { get; set; }
        public int LogCount { get; set; }
        public bool MustChangePassword { get; set; }
        public bool IsCurrentUser { get; set; }
    }
}
