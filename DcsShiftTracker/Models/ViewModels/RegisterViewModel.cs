using System.ComponentModel.DataAnnotations;

namespace DcsShiftTracker.Models.ViewModels
{
    /// <summary>Tworzenie konta operatora (dostępne wyłącznie dla administratora).</summary>
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Podaj login.")]
        [StringLength(30, MinimumLength = 3, ErrorMessage = "Login musi mieć od 3 do 30 znaków.")]
        [RegularExpression(@"^[A-Za-z0-9_\.]+$", ErrorMessage = "Login może zawierać litery, cyfry, kropkę i podkreślenie.")]
        [Display(Name = "Login:")]
        public string UserName { get; set; }

        [Required(ErrorMessage = "Podaj imię i nazwisko.")]
        [MaxLength(70)]
        [Display(Name = "Imię i nazwisko:")]
        public string FullName { get; set; }

        [MaxLength(20)]
        [Display(Name = "Numer konsoli:")]
        public string ConsoleNumber { get; set; }

        [Required(ErrorMessage = "Podaj hasło.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Hasło musi mieć co najmniej 8 znaków.")]
        [DataType(DataType.Password)]
        [Display(Name = "Hasło:")]
        public string Password { get; set; }

        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Hasła nie są identyczne.")]
        [Display(Name = "Powtórz hasło:")]
        public string ConfirmPassword { get; set; }

        [Display(Name = "Rola:")]
        public string Role { get; set; } = "Operator";
    }
}
