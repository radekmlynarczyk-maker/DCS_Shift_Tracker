namespace DcsShiftTracker.Models
{
    /// <summary>
    /// Logika 12-godzinnego systemu zmianowego: Dzienna 06:00-18:00, Nocna 18:00-06:00.
    /// </summary>
    public static class ShiftHelper
    {
        public const string Day = "Dzienna";
        public const string Night = "Nocna";

        public static string GetShiftName(DateTime t)
            => (t.Hour >= 6 && t.Hour < 18) ? Day : Night;

        public static DateTime GetShiftStart(DateTime t)
        {
            if (t.Hour >= 6 && t.Hour < 18) return t.Date.AddHours(6);
            if (t.Hour >= 18) return t.Date.AddHours(18);
            return t.Date.AddDays(-1).AddHours(18); // po północy - zmiana nocna zaczęła się wczoraj
        }
    }
}
