using System.ComponentModel.DataAnnotations;

namespace DcsShiftTracker.Models.ViewModels
{
    /// <summary>Zmiana hasła przez zalogowanego użytkownika (także wymuszona po haśle tymczasowym).</summary>
    public class ChangePasswordViewModel
    {
        [Required(ErrorMessage = "Podaj obecne hasło.")]
        [DataType(DataType.Password)]
        [Display(Name = "Obecne hasło:")]
        public string CurrentPassword { get; set; }

        [Required(ErrorMessage = "Podaj nowe hasło.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Hasło musi mieć co najmniej 8 znaków.")]
        [DataType(DataType.Password)]
        [Display(Name = "Nowe hasło:")]
        public string NewPassword { get; set; }

        [Required(ErrorMessage = "Powtórz nowe hasło.")]
        [DataType(DataType.Password)]
        [Compare("NewPassword", ErrorMessage = "Hasła nie są identyczne.")]
        [Display(Name = "Powtórz nowe hasło:")]
        public string ConfirmNewPassword { get; set; }
    }
}
