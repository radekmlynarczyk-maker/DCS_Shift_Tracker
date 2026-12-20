using System.Globalization;

namespace DcsShiftTracker.Models
{
    /// <summary>Dozwolone rodzaje parametrów i reguły ich wartości (whitelist po stronie serwera).</summary>
    public static class ParameterTypes
    {
        public const string Mode = "MODE";

        public static readonly string[] All = { "SP", "OP", "MODE", "PV", "HI_LIM", "LO_LIM", "TUNING" };

        /// <summary>Tryby pracy regulatora - jedyne dozwolone wartości dla parametru MODE.</summary>
        public static readonly string[] ModeValues = { "AUTO", "MAN", "PROGRAM", "REMOTE", "IDLE" };

        /// <summary>Parametry, których wartości muszą być liczbami (można je pokazać na trendzie).</summary>
        public static readonly string[] Numeric = { "SP", "OP", "PV", "HI_LIM", "LO_LIM" };

        public static bool IsMode(string parameter) => parameter == Mode;
        public static bool IsNumeric(string parameter) => Numeric.Contains(parameter);

        /// <summary>Odczyt liczby wpisanej z kropką lub przecinkiem dziesiętnym.</summary>
        public static bool TryParseNumber(string value, out double number) =>
            double.TryParse(value?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out number);

        /// <summary>
        /// Sprawdza i ujednolica wartość parametru: MODE tylko z listy trybów (wielkie litery),
        /// parametry liczbowe tylko liczby (przecinek zamieniany na kropkę), TUNING dowolny tekst.
        /// Zwraca komunikat błędu albo null, gdy wartość jest poprawna.
        /// </summary>
        public static string NormalizeValue(string parameter, string value, out string normalized)
        {
            normalized = value?.Trim();
            if (string.IsNullOrEmpty(normalized))
                return "Podaj wartość.";

            if (IsMode(parameter))
            {
                normalized = normalized.ToUpperInvariant();
                return ModeValues.Contains(normalized)
                    ? null
                    : "Dla MODE wybierz jeden z trybów: " + string.Join(", ", ModeValues) + ".";
            }

            if (IsNumeric(parameter))
            {
                if (!TryParseNumber(normalized, out _))
                    return $"Wartość parametru {parameter} musi być liczbą (np. 45 lub 45,5).";
                normalized = normalized.Replace(',', '.');
            }

            return null;
        }
    }
}
