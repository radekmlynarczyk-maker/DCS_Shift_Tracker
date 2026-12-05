namespace DcsShiftTracker.Models
{
    /// <summary>Dozwolone rodzaje parametrów (whitelist po stronie serwera).</summary>
    public static class ParameterTypes
    {
        public static readonly string[] All = { "SP", "OP", "MODE", "PV", "HI_LIM", "LO_LIM", "TUNING" };
    }
}
