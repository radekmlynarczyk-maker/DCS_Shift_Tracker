using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DcsShiftTracker.Models
{
    /// <summary>
    /// Pojedynczy wpis zmiany nastawy w systemie DCS.
    /// Model celowo nie zawiera żadnych danych krytycznych procesowo.
    /// </summary>
    public class ShiftLog
    {
        [Key]
        [Display(Name = "Identyfikator:")]
        public int Id { get; set; }

        [Required(ErrorMessage = "Proszę podać oznaczenie tagu DCS.")]
        [Display(Name = "Tag DCS:")]
        [MaxLength(30, ErrorMessage = "Tag może mieć maksymalnie 30 znaków.")]
        [RegularExpression(@"^[A-Z0-9_\-\.]+$", ErrorMessage = "Tag może zawierać tylko wielkie litery, cyfry, myślniki, kropki i podkreślenia.")]
        public string TagName { get; set; }

        [Required(ErrorMessage = "Wybierz rodzaj parametru.")]
        [Display(Name = "Parametr:")]
        [MaxLength(15)]
        public string ParameterType { get; set; }

        [Required(ErrorMessage = "Podaj wartość przed zmianą.")]
        [Display(Name = "Wartość przed:")]
        [MaxLength(20)]
        public string OldValue { get; set; }

        [Required(ErrorMessage = "Podaj nową wartość.")]
        [Display(Name = "Wartość po:")]
        [MaxLength(20)]
        public string NewValue { get; set; }

        [Display(Name = "Jednostka:")]
        [MaxLength(10)]
        public string Unit { get; set; }

        [Display(Name = "Notatka:")]
        [MaxLength(100)]
        public string Note { get; set; }

        [Display(Name = "Musi wrócić przed końcem zmiany:")]
        public bool RequiresRevert { get; set; }

        [Display(Name = "Przywrócono:")]
        public bool IsReverted { get; set; }

        [Display(Name = "Czas wprowadzenia:")]
        [DataType(DataType.DateTime)]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime CreatedAt { get; set; }

        [Display(Name = "Czas przywrócenia:")]
        [DataType(DataType.DateTime)]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime? RevertedAt { get; set; }

        // --- Kontynuacja wpisu (kolejna zmiana tego samego parametru) ---

        [Display(Name = "Kontynuacja wpisu:")]
        public int? PreviousLogId { get; set; }

        [ForeignKey("PreviousLogId")]
        public virtual ShiftLog PreviousLog { get; set; }

        [Display(Name = "Wartość bazowa:")]
        [MaxLength(20)]
        public string BaseValue { get; set; }   // wartość sprzed pierwszej zmiany w łańcuchu

        [Display(Name = "Zastąpiony kolejną zmianą:")]
        public bool IsSuperseded { get; set; }

        /// <summary>Wartość, do której trzeba wrócić (początek łańcucha kontynuacji).</summary>
        [NotMapped]
        public string RevertTo => string.IsNullOrEmpty(BaseValue) ? OldValue : BaseValue;

        /// <summary>Wpis wymaga jeszcze przywrócenia (i nie został zastąpiony kontynuacją).</summary>
        [NotMapped]
        public bool IsPending => RequiresRevert && !IsReverted && !IsSuperseded;

        [Display(Name = "Zmiana:")]
        [MaxLength(15)]
        public string ShiftType { get; set; }

        // Klucz obcy -> ProcessArea (opcjonalny)
        [Display(Name = "Obszar:")]
        public int? AreaId { get; set; }

        [ForeignKey("AreaId")]
        public virtual ProcessArea Area { get; set; }

        // Klucz obcy -> AspNetUsers
        [Display(Name = "Operator:")]
        public string UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual AppUser User { get; set; }
    }
}
