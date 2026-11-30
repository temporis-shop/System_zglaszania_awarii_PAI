using System.ComponentModel.DataAnnotations;

namespace MaintenanceHub.Models
{
    // Hala produkcyjna w zakładzie
    public class Hall
    {
        [Display(Name = "Identyfikator hali:")]
        public int HallId { get; set; }

        [Required(ErrorMessage = "Proszę podać nazwę hali.")]
        [Display(Name = "Nazwa hali:")]
        [StringLength(50, ErrorMessage = "Nazwa hali nie może być dłuższa niż 50 znaków.")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Opis hali:")]
        [StringLength(255, ErrorMessage = "Opis nie może być dłuższy niż 255 znaków.")]
        public string? Description { get; set; }

        // Zakład – relacja wymagana
        [Display(Name = "Zakład:")]
        public int PlantId { get; set; }
        public Plant Plant { get; set; } = null!;

        // Maszyny ustawione w hali
        public ICollection<Machine> Machines { get; set; } = new List<Machine>();
    }
}
