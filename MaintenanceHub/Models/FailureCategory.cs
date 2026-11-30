using System.ComponentModel.DataAnnotations;

namespace MaintenanceHub.Models
{
    // Kategoria awarii (katalog awarii) – odpowiednik klasy Category z modułu 3
    public class FailureCategory
    {
        [Key]
        [Display(Name = "Identyfikator kategorii:")]
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Proszę podać nazwę kategorii.")]
        [Display(Name = "Nazwa kategorii:")]
        [StringLength(50, ErrorMessage = "Nazwa kategorii nie może być dłuższa niż 50 znaków.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Proszę podać opis kategorii.")]
        [Display(Name = "Opis kategorii:")]
        [StringLength(255, ErrorMessage = "Opis kategorii nie może być dłuższy niż 255 znaków.")]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Proszę podać nazwę ikony.")]
        [Display(Name = "Ikona kategorii (Bootstrap Icons):")]
        [StringLength(30, ErrorMessage = "Nazwa ikony kategorii nie może być dłuższa niż 30 znaków.")]
        public string Icon { get; set; } = "bi-gear";

        [Required(ErrorMessage = "Proszę podać kolor kategorii.")]
        [Display(Name = "Kolor kategorii:")]
        [RegularExpression(@"^#[0-9A-Fa-f]{6}$", ErrorMessage = "Kolor podaj w formacie #RRGGBB.")]
        public string Color { get; set; } = "#2563EB";

        [Display(Name = "Czy aktywna?")]
        public bool Active { get; set; } = true;

        [Display(Name = "Czy wyświetlać?")]
        public bool Display { get; set; } = true;

        // Zgłoszenia przypisane do kategorii
        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
    }
}
