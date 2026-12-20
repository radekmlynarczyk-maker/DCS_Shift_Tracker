namespace DcsShiftTracker.Models.ViewModels
{
    public class AdminHistoryViewModel
    {
        public string Tag { get; set; }
        public string Param { get; set; }
        public string Operator { get; set; }
        public string Status { get; set; }
        public IEnumerable<ShiftLog> Items { get; set; }
    }

    public class UserListItem
    {
        public string Id { get; set; }
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string ConsoleNumber { get; set; }
        public string Roles { get; set; }
        public int LogCount { get; set; }
        public bool MustChangePassword { get; set; }
        public bool IsCurrentUser { get; set; }
    }
}
