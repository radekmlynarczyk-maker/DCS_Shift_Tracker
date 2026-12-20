using DcsShiftTracker.Services;

namespace DcsShiftTracker.Models.ViewModels
{
    /// <summary>Dane strony trendu punktu pomiarowego (dla technologa i administratora).</summary>
    public class TrendViewModel
    {
        public string Tag { get; set; }
        public string Param { get; set; }
        public string Range { get; set; } = "7d";
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public string Color { get; set; } = "#0dcaf0";
        public double? Low { get; set; }
        public double? High { get; set; }
        public bool SettingsFromQuery { get; set; }

        public List<string> Tags { get; set; } = new();
        public List<string> Params { get; set; } = new();
        public TrendResult Result { get; set; } = new();
        public int OutOfBandCount { get; set; }
        public string ChartJson { get; set; }

        public bool IsOutOfBand(double value) =>
            (Low.HasValue && value < Low.Value) || (High.HasValue && value > High.Value);
    }
}
