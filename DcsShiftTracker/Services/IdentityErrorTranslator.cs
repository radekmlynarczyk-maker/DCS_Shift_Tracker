using Microsoft.AspNetCore.Identity;

namespace DcsShiftTracker.Services
{
    /// <summary>Polskie komunikaty dla najczęstszych błędów ASP.NET Core Identity.</summary>
    public static class IdentityErrorTranslator
    {
        public static string Translate(IdentityError error) => error.Code switch
        {
            "DuplicateUserName" => "Login jest już zajęty.",
            "InvalidUserName" => "Login zawiera niedozwolone znaki.",
            "PasswordMismatch" => "Obecne hasło jest nieprawidłowe.",
            "PasswordTooShort" => "Hasło jest za krótkie (min. 8 znaków).",
            "PasswordRequiresDigit" => "Hasło musi zawierać cyfrę.",
            "PasswordRequiresUpper" => "Hasło musi zawierać wielką literę.",
            "PasswordRequiresLower" => "Hasło musi zawierać małą literę.",
            "PasswordRequiresNonAlphanumeric" => "Hasło musi zawierać znak specjalny (np. ! # @).",
            "PasswordRequiresUniqueChars" => "Hasło musi zawierać więcej różnych znaków.",
            "InvalidToken" => "Operacja wygasła - spróbuj ponownie.",
            _ => error.Description
        };
    }
}
