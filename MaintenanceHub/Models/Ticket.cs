using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MaintenanceHub.Models
{
    // Zgłoszenie awarii wraz z protokołem naprawy
    public class Ticket
    {
        [Display(Name = "Identyfikator zgłoszenia:")]
        public int TicketId { get; set; }

        [Display(Name = "Nr zgłoszenia:")]
        [StringLength(20)]
        public string Number { get; set; } = string.Empty;

        [Required(ErrorMessage = "Proszę opisać objawy awarii.")]
        [Display(Name = "Opis objawów awarii:")]
        [StringLength(1000, MinimumLength = 10,
            ErrorMessage = "Opis musi mieć od 10 do 1000 znaków.")]
        [DataType(DataType.MultilineText)]
        public string Description { get; set; } = string.Empty;

        [Display(Name = "Priorytet:")]
        public TicketPriority Priority { get; set; } = TicketPriority.Normal;

        [Display(Name = "Status:")]
        public TicketStatus Status { get; set; } = TicketStatus.New;

        [Display(Name = "Czas zgłoszenia:")]
        [DataType(DataType.DateTime)]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime ReportedAt { get; set; } = DateTime.Now;

        [Display(Name = "Czas przyjęcia:")]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime? AcceptedAt { get; set; }

        #region protokół naprawy
        [Display(Name = "Czas rozpoczęcia naprawy:")]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime? RepairStartedAt { get; set; }

        [Display(Name = "Czas zakończenia naprawy:")]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime? RepairEndedAt { get; set; }

        [Display(Name = "Rozpoznana przyczyna awarii:")]
        [StringLength(500, ErrorMessage = "Opis przyczyny nie może przekraczać 500 znaków.")]
        public string? RootCause { get; set; }

        [Display(Name = "Wykonane czynności naprawcze:")]
        [StringLength(1000, ErrorMessage = "Opis czynności nie może przekraczać 1000 znaków.")]
        [DataType(DataType.MultilineText)]
        public string? ActionsTaken { get; set; }

        [Display(Name = "Wymienione części zamienne:")]
        [StringLength(255, ErrorMessage = "Lista części nie może przekraczać 255 znaków.")]
        public string? ReplacedParts { get; set; }

        [Display(Name = "Pobrano z magazynu:")]
        [StringLength(100, ErrorMessage = "Nazwa magazynu nie może przekraczać 100 znaków.")]
        public string? PartsSource { get; set; }

        [Display(Name = "Urządzenie wróciło do pełnej sprawności")]
        public bool OperationalAfterRepair { get; set; }
        #endregion

        #region odbiór naprawy
        [Display(Name = "Czas zamknięcia:")]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime? ClosedAt { get; set; }

        [Display(Name = "Ocena jakości naprawy:")]
        [Range(1, 5, ErrorMessage = "Proszę wybrać ocenę od 1 do 5.")]
        public Rating? ClosureRating { get; set; }

        [Display(Name = "Komentarz przy odbiorze:")]
        [StringLength(500, ErrorMessage = "Komentarz nie może przekraczać 500 znaków.")]
        public string? ClosureComment { get; set; }
        #endregion

        // Maszyna, której dotyczy awaria – relacja wymagana
        [Display(Name = "Urządzenie / maszyna:")]
        public int MachineId { get; set; }
        public Machine Machine { get; set; } = null!;

        // Kategoria awarii – relacja wymagana
        [Display(Name = "Kategoria awarii:")]
        public int CategoryId { get; set; }
        public FailureCategory Category { get; set; } = null!;

        // Zgłaszający pracownik – relacja opcjonalna
        [Display(Name = "Zgłaszający:")]
        public string? ReporterId { get; set; }
        public AppUser? Reporter { get; set; }

        // Serwisant realizujący zgłoszenie – relacja opcjonalna
        [Display(Name = "Serwisant:")]
        public string? TechnicianId { get; set; }
        public AppUser? Technician { get; set; }

        // Historia operacji (Audit Trail)
        public ICollection<TicketEvent> Events { get; set; } = new List<TicketEvent>();

        // Dokumentacja fotograficzna
        public ICollection<TicketPhoto> Photos { get; set; } = new List<TicketPhoto>();

        #region pola nieodwzorowywane w bazie
        // Zgłoszenie w toku (nie naprawione, nie zamknięte)
        [NotMapped]
        public bool IsOpen => Status <= TicketStatus.AwaitingParts;

        // Czas reakcji: od zgłoszenia do przyjęcia
        [NotMapped]
        public TimeSpan? ReactionTime => AcceptedAt.HasValue ? AcceptedAt.Value - ReportedAt : null;

        // Czas naprawy (MTTR jednego zgłoszenia)
        [NotMapped]
        public TimeSpan? RepairTime => RepairStartedAt.HasValue && RepairEndedAt.HasValue
            ? RepairEndedAt.Value - RepairStartedAt.Value
            : null;
        #endregion
    }
}
