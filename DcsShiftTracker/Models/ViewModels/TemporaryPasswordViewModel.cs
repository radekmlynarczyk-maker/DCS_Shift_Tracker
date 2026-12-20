namespace DcsShiftTracker.Models.ViewModels
{
    /// <summary>Jednorazowe wyświetlenie hasła tymczasowego administratorowi.</summary>
    public class TemporaryPasswordViewModel
    {
        public string UserName { get; set; }
        public string FullName { get; set; }
        public string Password { get; set; }
        public bool IsReset { get; set; }
    }
}
