using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace DcsShiftTracker.Models
{
    /// <summary>
    /// Rozszerzenie systemowego użytkownika Identity o dane operatora DCS.
    /// </summary>
    public class AppUser : IdentityUser
    {
        [Display(Name = "Imię i nazwisko:")]
        [MaxLength(70)]
        public string FullName { get; set; }

        [Display(Name = "Numer konsoli:")]
        [MaxLength(20)]
        public string ConsoleNumber { get; set; }

        [Display(Name = "Brygada:")]
        [MaxLength(1)]
        public string Brigade { get; set; }

        // Hasło nadane przez administratora - przy logowaniu trzeba ustawić własne
        [Display(Name = "Wymagana zmiana hasła:")]
        public bool MustChangePassword { get; set; }

        // Relacja 1:N - jeden operator posiada wiele wpisów
        public virtual List<ShiftLog> ShiftLogs { get; set; }
    }
}
