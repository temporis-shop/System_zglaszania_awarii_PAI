using System.ComponentModel.DataAnnotations;

namespace MaintenanceHub.Models
{
    // Wpis w niezmiennej historii zgłoszenia (Audit Trail)
    public class TicketEvent
    {
        public int TicketEventId { get; set; }

        [Display(Name = "Rodzaj zdarzenia:")]
        public TicketEventType Type { get; set; }

        [Display(Name = "Data zdarzenia:")]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm:ss}")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [Required]
        [Display(Name = "Opis zdarzenia:")]
        [StringLength(150)]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Notatka:")]
        [StringLength(500, ErrorMessage = "Notatka nie może przekraczać 500 znaków.")]
        public string? Note { get; set; }

        // Zgłoszenie – relacja wymagana
        public int TicketId { get; set; }
        public Ticket Ticket { get; set; } = null!;

        // Autor wpisu – relacja opcjonalna (puste = system)
        [Display(Name = "Wykonał:")]
        public string? UserId { get; set; }
        public AppUser? User { get; set; }
    }
}
