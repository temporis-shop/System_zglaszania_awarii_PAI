using System.ComponentModel.DataAnnotations;

namespace MaintenanceHub.Models
{
    // Zdjęcie dołączone do zgłoszenia (plik w wwwroot/img)
    public class TicketPhoto
    {
        public int TicketPhotoId { get; set; }

        [Required]
        [Display(Name = "Plik zdjęcia:")]
        [StringLength(128, ErrorMessage = "Nazwa pliku nie może przekraczać 128 znaków.")]
        public string FileName { get; set; } = string.Empty;

        [Display(Name = "Rodzaj zdjęcia:")]
        public PhotoKind Kind { get; set; } = PhotoKind.BeforeRepair;

        [Display(Name = "Podpis:")]
        [StringLength(100, ErrorMessage = "Podpis nie może przekraczać 100 znaków.")]
        public string? Caption { get; set; }

        [Display(Name = "Dodano:")]
        [DisplayFormat(DataFormatString = "{0:dd.MM.yyyy HH:mm}")]
        public DateTime AddedAt { get; set; } = DateTime.Now;

        [Display(Name = "Dodał:")]
        [StringLength(100)]
        public string? AddedBy { get; set; }

        // Zgłoszenie – relacja wymagana
        public int TicketId { get; set; }
        public Ticket Ticket { get; set; } = null!;
    }
}
