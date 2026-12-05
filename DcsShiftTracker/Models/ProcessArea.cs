using System.ComponentModel.DataAnnotations;

namespace DcsShiftTracker.Models
{
    /// <summary>
    /// Słownik obszarów (węzłów) technologicznych - nazwy ogólne, bez danych wrażliwych.
    /// Zarządzany przez administratora.
    /// </summary>
    public class ProcessArea
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Podaj nazwę obszaru.")]
        [Display(Name = "Nazwa obszaru:")]
        [MaxLength(50, ErrorMessage = "Nazwa może mieć maksymalnie 50 znaków.")]
        public string Name { get; set; }

        [Display(Name = "Aktywny (widoczny w formularzu):")]
        public bool IsActive { get; set; } = true;

        public virtual List<ShiftLog> ShiftLogs { get; set; }
    }
}
