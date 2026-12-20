namespace DcsShiftTracker.Models.ViewModels
{
    /// <summary>Raport zdania zmiany.</summary>
    public class HandoverViewModel
    {
        public string ShiftName { get; set; }
        public string OperatorName { get; set; }
        public DateTime ShiftStart { get; set; }
        public DateTime GeneratedAt { get; set; }
        public int TotalChangesCount { get; set; }
        public IEnumerable<ShiftLog> PendingReverts { get; set; }
        public IEnumerable<ShiftLog> RevertedThisShift { get; set; }
        public IEnumerable<ShiftLog> PermanentChanges { get; set; }
        public string SummaryText { get; set; }

        /// <summary>Raport tej zmiany wysłany do zatwierdzenia (null - jeszcze nie wysłano).</summary>
        public HandoverReport Report { get; set; }
    }
}
