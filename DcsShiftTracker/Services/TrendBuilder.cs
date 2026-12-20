using DcsShiftTracker.Models;

namespace DcsShiftTracker.Services
{
    /// <summary>Punkt linii trendu (wartość obowiązująca od chwili Time).</summary>
    public class TrendPoint
    {
        public DateTime Time { get; set; }
        public double Value { get; set; }
        public int? EventIndex { get; set; }     // null = punkt pomocniczy (początek/koniec okresu)
    }

    /// <summary>Zdarzenie, które zmieniło wartość punktu pomiarowego.</summary>
    public class TrendEvent
    {
        public int LogId { get; set; }
        public DateTime Time { get; set; }
        public double Value { get; set; }
        public bool IsRevert { get; set; }
        public bool IsContinuation { get; set; }
        public string FromValue { get; set; }
        public string ToValue { get; set; }
        public string Operator { get; set; }
        public string Note { get; set; }
    }

    public class TrendResult
    {
        public List<TrendPoint> Points { get; } = new();
        public List<TrendEvent> Events { get; } = new();
        public double? Min { get; set; }
        public double? Max { get; set; }
        public double? Current { get; set; }
        public string Unit { get; set; }
        public int SkippedCount { get; set; }    // wpisy z wartością nieliczbową (pominięte)
        public bool HasData => Points.Count > 0;
    }

    /// <summary>
    /// Buduje przebieg wartości punktu pomiarowego (tag + parametr) na podstawie wpisów zmian:
    /// każda zmiana ustawia nową wartość, a przywrócenie wraca do wartości bazowej.
    /// Wartość obowiązuje do następnego zdarzenia (wykres schodkowy).
    /// </summary>
    public static class TrendBuilder
    {
        public static TrendResult Build(IEnumerable<ShiftLog> logs, DateTime from, DateTime to)
        {
            var result = new TrendResult();
            var all = new List<TrendEvent>();
            double? baseline = null;          // wartość sprzed pierwszej zarejestrowanej zmiany
            var first = true;

            foreach (var log in logs.OrderBy(l => l.CreatedAt).ThenBy(l => l.Id))
            {
                if (!ParameterTypes.TryParseNumber(log.NewValue, out var newValue))
                {
                    result.SkippedCount++;
                    continue;
                }

                if (first)
                {
                    if (ParameterTypes.TryParseNumber(log.OldValue, out var oldValue))
                        baseline = oldValue;
                    first = false;
                }

                if (!string.IsNullOrWhiteSpace(log.Unit))
                    result.Unit = log.Unit;

                var operatorName = log.User?.FullName ?? log.User?.UserName ?? "-";
                all.Add(new TrendEvent
                {
                    LogId = log.Id, Time = log.CreatedAt, Value = newValue,
                    IsContinuation = log.PreviousLogId.HasValue,
                    FromValue = log.OldValue, ToValue = log.NewValue,
                    Operator = operatorName, Note = log.Note
                });

                if (log.IsReverted && log.RevertedAt.HasValue &&
                    ParameterTypes.TryParseNumber(log.RevertTo, out var revertValue))
                {
                    all.Add(new TrendEvent
                    {
                        LogId = log.Id, Time = log.RevertedAt.Value, Value = revertValue, IsRevert = true,
                        FromValue = log.NewValue, ToValue = log.RevertTo,
                        Operator = operatorName, Note = log.Note
                    });
                }
            }

            if (all.Count == 0)
                return result;

            all = all.OrderBy(e => e.Time).ThenBy(e => e.IsRevert).ToList();

            // Stan na początku okresu: ostatnie zdarzenie przed nim albo wartość sprzed pierwszej zmiany
            var before = all.LastOrDefault(e => e.Time < from);
            double? start = before != null ? before.Value : baseline;

            if (start.HasValue)
                result.Points.Add(new TrendPoint { Time = from, Value = start.Value });

            foreach (var e in all.Where(e => e.Time >= from && e.Time <= to))
            {
                result.Events.Add(e);
                result.Points.Add(new TrendPoint { Time = e.Time, Value = e.Value, EventIndex = result.Events.Count - 1 });
            }

            var last = result.Events.Count > 0 ? result.Events[^1].Value : start;
            if (last.HasValue)
            {
                result.Points.Add(new TrendPoint { Time = to, Value = last.Value });   // wartość trwa do końca okresu
                result.Current = last;
            }

            if (result.Points.Count > 0)
            {
                result.Min = result.Points.Min(p => p.Value);
                result.Max = result.Points.Max(p => p.Value);
            }

            return result;
        }
    }
}
