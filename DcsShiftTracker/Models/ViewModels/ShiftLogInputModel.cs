using System.ComponentModel.DataAnnotations;

namespace DcsShiftTracker.Models.ViewModels
{
    /// <summary>
    /// Model formularza dodawania/edycji wpisu. Zawiera wyłącznie pola, które użytkownik
    /// może ustawić - chroni to przed atakiem Over-Posting (UserId, CreatedAt itd. są ustawiane na serwerze).
    /// </summary>
    public class ShiftLogInputModel
    {
        public int Id { get; set; }

        /// <summary>Id wpisu, którego kontynuacją jest nowy wpis (opcjonalne).</summary>
        public int? PreviousLogId { get; set; }

        [Required(ErrorMessage = "Proszę podać tag DCS.")]
        [Display(Name = "Tag DCS")]
        [MaxLength(30, ErrorMessage = "Tag może mieć maksymalnie 30 znaków.")]
        [RegularExpression(@"^[A-Za-z0-9]+$", ErrorMessage = "Tag może zawierać tylko litery i cyfry - bez spacji, myślników i innych znaków (np. FIC102).")]
        public string TagName { get; set; }

        [Required(ErrorMessage = "Wybierz parametr.")]
        [Display(Name = "Parametr")]
        public string ParameterType { get; set; } = "SP";

        [Required(ErrorMessage = "Podaj wartość przed zmianą.")]
        [Display(Name = "Wartość PRZED")]
        [MaxLength(20, ErrorMessage = "Maksymalnie 20 znaków.")]
        public string OldValue { get; set; }

        [Required(ErrorMessage = "Podaj nową wartość.")]
        [Display(Name = "Wartość PO")]
        [MaxLength(20, ErrorMessage = "Maksymalnie 20 znaków.")]
        public string NewValue { get; set; }

        [Display(Name = "Jednostka")]
        [MaxLength(10, ErrorMessage = "Maksymalnie 10 znaków.")]
        public string Unit { get; set; }

        [Display(Name = "Notatka (opcjonalnie)")]
        [MaxLength(100, ErrorMessage = "Maksymalnie 100 znaków.")]
        public string Note { get; set; }

        [Display(Name = "Obszar")]
        public int? AreaId { get; set; }

        [Display(Name = "Musi wrócić przed końcem zmiany")]
        public bool RequiresRevert { get; set; } = true;
    }
}
