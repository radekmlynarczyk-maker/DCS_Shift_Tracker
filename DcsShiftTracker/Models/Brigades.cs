namespace DcsShiftTracker.Models
{
    /// <summary>Brygady w 12-godzinnym systemie zmianowym (whitelist po stronie serwera).</summary>
    public static class Brigades
    {
        public static readonly string[] All = { "A", "B", "C", "D" };

        public static bool IsValid(string brigade) => All.Contains(brigade);
    }
}
