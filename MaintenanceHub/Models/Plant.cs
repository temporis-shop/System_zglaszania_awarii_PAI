using System.ComponentModel.DataAnnotations;

namespace MaintenanceHub.Models
{
    // Zakład produkcyjny
    public class Plant
    {
        [Key]
        [Display(Name = "Identyfikator zakładu:")]
        public int PlantId { get; set; }

        [Required(ErrorMessage = "Proszę podać nazwę zakładu.")]
        [Display(Name = "Nazwa zakładu:")]
        [StringLength(50, ErrorMessage = "Nazwa zakładu nie może być dłuższa niż 50 znaków.")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Proszę podać kod zakładu.")]
        [Display(Name = "Kod zakładu:")]
        [StringLength(10, ErrorMessage = "Kod zakładu nie może być dłuższy niż 10 znaków.")]
        public string Code { get; set; } = string.Empty;

        [Display(Name = "Adres:")]
        [StringLength(120, ErrorMessage = "Adres nie może być dłuższy niż 120 znaków.")]
        public string? Address { get; set; }

        [Display(Name = "Opis zakładu:")]
        [StringLength(255, ErrorMessage = "Opis nie może być dłuższy niż 255 znaków.")]
        [DataType(DataType.MultilineText)]
        public string? Description { get; set; }

        [Display(Name = "Czy aktywny?")]
        public bool Active { get; set; } = true;

        // Hale należące do zakładu
        public ICollection<Hall> Halls { get; set; } = new List<Hall>();

        // Pracownicy przypisani do zakładu
        public ICollection<AppUser> Users { get; set; } = new List<AppUser>();
    }
}
