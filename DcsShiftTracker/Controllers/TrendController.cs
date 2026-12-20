using System.Text.Json;
using System.Text.RegularExpressions;
using DcsShiftTracker.Data;
using DcsShiftTracker.Models;
using DcsShiftTracker.Models.ViewModels;
using DcsShiftTracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DcsShiftTracker.Controllers
{
    /// <summary>Trendy graficzne punktów pomiarowych - podgląd dla technologa i administratora.</summary>
    [Authorize(Roles = "Admin,Technolog")]
    public class TrendController : Controller
    {
        private const string DefaultColor = "#0dcaf0";
        private const int MaxDays = 366;

        private static readonly Dictionary<string, TimeSpan> Ranges = new()
        {
            ["12h"] = TimeSpan.FromHours(12),
            ["24h"] = TimeSpan.FromHours(24),
            ["7d"] = TimeSpan.FromDays(7),
            ["30d"] = TimeSpan.FromDays(30),
            ["90d"] = TimeSpan.FromDays(90)
        };

        private readonly ApplicationDbContext _context;

        public TrendController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /Trend?tag=FIC102&param=SP&range=7d&color=%230dcaf0&low=40&high=60
        [HttpGet]
        public async Task<IActionResult> Index(string tag, string param, string range,
            DateTime? from, DateTime? to, string color, string low, string high)
        {
            var now = DateTime.Now;
            var numeric = ParameterTypes.Numeric;

            // Punkty pomiarowe (tag + parametr liczbowy), dla których są wpisy w bazie
            var points = await _context.ShiftLogs.AsNoTracking()
                .Where(s => numeric.Contains(s.ParameterType))
                .GroupBy(s => new { s.TagName, s.ParameterType })
                .Select(g => new { g.Key.TagName, g.Key.ParameterType, Last = g.Max(s => s.CreatedAt) })
                .ToListAsync();

            var vm = new TrendViewModel
            {
                Tags = points.Select(p => p.TagName).Distinct().OrderBy(t => t).ToList()
            };

            // Tag i parametr - tylko wartości istniejące w bazie (domyślnie ostatnio zmieniany punkt)
            tag = tag?.Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(tag) || !vm.Tags.Contains(tag))
                tag = points.OrderByDescending(p => p.Last).FirstOrDefault()?.TagName;
            vm.Tag = tag;

            vm.Params = points.Where(p => p.TagName == tag)
                .Select(p => p.ParameterType)
                .OrderBy(p => Array.IndexOf(ParameterTypes.All, p))
                .ToList();
            vm.Param = vm.Params.Contains(param) ? param : (vm.Params.Contains("SP") ? "SP" : vm.Params.FirstOrDefault());

            // Okres: gotowy zakres albo własne daty (maks. rok)
            if (range == "custom" && from.HasValue && to.HasValue && from < to)
            {
                vm.Range = "custom";
                vm.From = from.Value;
                vm.To = to.Value;
            }
            else
            {
                vm.Range = range != null && Ranges.ContainsKey(range) ? range : "7d";
                vm.To = now;
                vm.From = now - Ranges[vm.Range];
            }
            if ((vm.To - vm.From).TotalDays > MaxDays)
                vm.From = vm.To.AddDays(-MaxDays);

            // Wygląd: kolor linii i widełki (dolna/górna granica)
            vm.Color = color != null && Regex.IsMatch(color, "^#[0-9a-fA-F]{6}$") ? color.ToLowerInvariant() : DefaultColor;
            vm.Low = ParameterTypes.TryParseNumber(low, out var lowValue) ? lowValue : null;
            vm.High = ParameterTypes.TryParseNumber(high, out var highValue) ? highValue : null;
            if (vm.Low.HasValue && vm.High.HasValue && vm.Low > vm.High)
                (vm.Low, vm.High) = (vm.High, vm.Low);
            vm.SettingsFromQuery = color != null || low != null || high != null;

            if (vm.Tag != null && vm.Param != null)
            {
                var end = vm.To > now ? now : vm.To;      // linia nie wybiega w przyszłość
                var logs = await _context.ShiftLogs.AsNoTracking()
                    .Include(s => s.User)
                    .Where(s => s.TagName == vm.Tag && s.ParameterType == vm.Param && s.CreatedAt <= end)
                    .OrderBy(s => s.CreatedAt)
                    .ToListAsync();

                vm.Result = TrendBuilder.Build(logs, vm.From, end);
                vm.OutOfBandCount = vm.Result.Events.Count(e => vm.IsOutOfBand(e.Value));
            }

            vm.ChartJson = BuildChartJson(vm);
            return View(vm);
        }

        // Dane dla wykresu: czas jako milisekundy (czas lokalny zapisany w bazie, bez przeliczania stref)
        private static string BuildChartJson(TrendViewModel vm)
        {
            static long Ms(DateTime t) =>
                new DateTimeOffset(DateTime.SpecifyKind(t, DateTimeKind.Utc)).ToUnixTimeMilliseconds();

            var data = new
            {
                tag = vm.Tag,
                param = vm.Param,
                unit = vm.Result.Unit,
                from = Ms(vm.From),
                to = Ms(vm.To),
                settingsFromQuery = vm.SettingsFromQuery,
                points = vm.Result.Points.Select(p => new { x = Ms(p.Time), y = p.Value, e = p.EventIndex }),
                events = vm.Result.Events.Select(e => new
                {
                    revert = e.IsRevert,
                    cont = e.IsContinuation,
                    from = e.FromValue,
                    to = e.ToValue,
                    op = e.Operator,
                    note = e.Note
                })
            };

            // Domyślny koder System.Text.Json zamienia < > & na sekwencje \u003C itd. -
            // dane można bezpiecznie osadzić w znaczniku <script type="application/json">
            return JsonSerializer.Serialize(data);
        }
    }
}
