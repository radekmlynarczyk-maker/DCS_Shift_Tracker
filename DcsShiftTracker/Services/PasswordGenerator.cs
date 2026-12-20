using System.Security.Cryptography;

namespace DcsShiftTracker.Services
{
    /// <summary>
    /// Generator haseł tymczasowych nadawanych przez administratora.
    /// Korzysta z kryptograficznie bezpiecznego generatora liczb losowych (RandomNumberGenerator)
    /// i zawsze spełnia politykę haseł Identity: wielka i mała litera, cyfra, znak specjalny.
    /// </summary>
    public static class PasswordGenerator
    {
        // Bez znaków łatwych do pomylenia przy przepisywaniu z ekranu: 0/O, 1/l/I
        private const string Upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        private const string Lower = "abcdefghijkmnopqrstuvwxyz";
        private const string Digits = "23456789";
        private const string Special = "!#$%*+-=?@";

        public static string Generate(int length = 12)
        {
            if (length < 8)
                throw new ArgumentOutOfRangeException(nameof(length), "Hasło musi mieć co najmniej 8 znaków.");

            const string all = Upper + Lower + Digits + Special;

            // Po jednym znaku z każdej grupy, reszta z pełnej puli
            var chars = new List<char> { Pick(Upper), Pick(Lower), Pick(Digits), Pick(Special) };
            while (chars.Count < length)
                chars.Add(Pick(all));

            // Tasowanie Fisher-Yates, żeby wymagane znaki nie stały zawsze na początku
            for (int i = chars.Count - 1; i > 0; i--)
            {
                int j = RandomNumberGenerator.GetInt32(i + 1);
                (chars[i], chars[j]) = (chars[j], chars[i]);
            }

            return new string(chars.ToArray());
        }

        private static char Pick(string set) => set[RandomNumberGenerator.GetInt32(set.Length)];
    }
}
