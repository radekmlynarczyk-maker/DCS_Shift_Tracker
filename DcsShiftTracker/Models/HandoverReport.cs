using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DcsShiftTracker.Models
{
    /// <summary>Status raportu zdania zmiany w procesie zatwierdzania.</summary>
    public enum ReportStatus
    {
        Submitted,   // wysłany - oczekuje na zatwierdzenie
        Approved,    // zatwierdzony - wpisy zmiany są zablokowane do edycji
        Returned     // odesłany do poprawy z komentarzem
    }

    public static class ReportStatusExtensions
    {
        public static string ToLabel(this ReportStatus status) => status switch
        {
            ReportStatus.Submitted => "Oczekuje na zatwierdzenie",
            ReportStatus.Approved => "Zatwierdzony",
            ReportStatus.Returned => "Do poprawy",
            _ => status.ToString()
        };

        public static string BadgeClass(this ReportStatus status) => status switch
        {
            ReportStatus.Submitted => "bg-warning text-dark",
            ReportStatus.Approved => "bg-success",
            ReportStatus.Returned => "bg-danger",
            _ => "bg-secondary"
        };
    }

    /// <summary>
    /// Raport zdania zmiany wysłany do zatwierdzenia. Przechowuje zamrożoną kopię podsumowania
    /// z chwili wysłania - późniejsze zmiany wpisów nie zmieniają zatwierdzonego dokumentu.
    /// Jeden raport na operatora i zmianę (ponowne wysłanie aktualizuje kopię).
    /// </summary>
    public class HandoverReport
    {
        [Key]
        public int Id { get; set; }

        [Display(Name = "Operator:")]
        [Required]
        public string UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual AppUser User { get; set; }

        [Display(Name = "Zmiana:")]
        [Required, MaxLength(15)]
        public string ShiftType { get; set; }

        [Display(Name = "Początek zmiany:")]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime ShiftStart { get; set; }

        [Display(Name = "Brygada:")]
        [MaxLength(1)]
        public string Brigade { get; set; }      // brygada operatora w chwili wysłania

        [Display(Name = "Wysłano:")]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime SubmittedAt { get; set; }

        [Display(Name = "Treść raportu:")]
        [Required]
        public string SummaryText { get; set; }

        [Display(Name = "Do przywrócenia:")]
        public int PendingCount { get; set; }

        [Display(Name = "Zmiany trwałe:")]
        public int PermanentCount { get; set; }

        [Display(Name = "Przywrócone:")]
        public int RevertedCount { get; set; }

        [Display(Name = "Uwagi operatora:")]
        [MaxLength(500, ErrorMessage = "Uwagi mogą mieć maksymalnie 500 znaków.")]
        public string OperatorNote { get; set; }

        [Display(Name = "Status:")]
        public ReportStatus Status { get; set; } = ReportStatus.Submitted;

        [Display(Name = "Sprawdził:")]
        public string ReviewerId { get; set; }

        [ForeignKey("ReviewerId")]
        public virtual AppUser Reviewer { get; set; }

        [Display(Name = "Data decyzji:")]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime? ReviewedAt { get; set; }

        [Display(Name = "Komentarz przełożonego:")]
        [MaxLength(500, ErrorMessage = "Komentarz może mieć maksymalnie 500 znaków.")]
        public string ReviewComment { get; set; }
    }
}
