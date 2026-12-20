using System.ComponentModel.DataAnnotations;

namespace DcsShiftTracker.Models.ViewModels
{
    /// <summary>
    /// Tworzenie konta (dostępne wyłącznie dla administratora). Hasła nie podaje się w formularzu -
    /// system losuje hasło tymczasowe, które użytkownik musi zmienić przy pierwszym logowaniu.
    /// </summary>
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

        [Display(Name = "Brygada:")]
        public string Brigade { get; set; }

        [Display(Name = "Rola:")]
        public string Role { get; set; } = "Operator";
    }
}
