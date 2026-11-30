using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MaintenanceHub.Models
{
    // Maszyna / urządzenie objęte utrzymaniem ruchu
    public class Machine
    {
        [Display(Name = "Identyfikator maszyny:")]
        public int MachineId { get; set; }

        [Required(ErrorMessage = "Proszę podać kod maszyny.")]
        [Display(Name = "Kod maszyny:")]
        [StringLength(20, ErrorMessage = "Kod maszyny nie może być dłuższy niż 20 znaków.")]
        [RegularExpression(@"^[A-Z0-9\-]+$",
            ErrorMessage = "Kod może zawierać tylko wielkie litery, cyfry i myślnik (np. PK-01).")]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "Proszę podać nazwę maszyny.")]
        [Display(Name = "Nazwa (typ) maszyny:")]
        [StringLength(50, ErrorMessage = "Nazwa maszyny nie może być dłuższa niż 50 znaków.")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Pełny opis:")]
        [StringLength(255, ErrorMessage = "Opis nie może być dłuższy niż 255 znaków.")]
        public string? Description { get; set; }

        [Display(Name = "Producent:")]
        [StringLength(50, ErrorMessage = "Nazwa producenta nie może być dłuższa niż 50 znaków.")]
        public string? Manufacturer { get; set; }

        [Display(Name = "Model:")]
        [StringLength(50, ErrorMessage = "Model nie może być dłuższy niż 50 znaków.")]
        public string? Model { get; set; }

        [Display(Name = "Numer seryjny:")]
        [StringLength(50, ErrorMessage = "Numer seryjny nie może być dłuższy niż 50 znaków.")]
        public string? SerialNumber { get; set; }

        [Display(Name = "Linia produkcyjna:")]
        [StringLength(20, ErrorMessage = "Oznaczenie linii nie może być dłuższe niż 20 znaków.")]
        public string? Line { get; set; }

        [Display(Name = "Stan maszyny:")]
        public MachineState State { get; set; } = MachineState.Online;

        [Display(Name = "Dokumentacja DTR (PDF):")]
        [StringLength(128, ErrorMessage = "Nazwa pliku nie może przekraczać 128 znaków.")]
        public string? DocumentationFile { get; set; }

        #region pola nieodwzorowywane w bazie
        // Etykieta używana w tabelach, np. „Pakowaczka PK-01”
        [NotMapped]
        [Display(Name = "Maszyna:")]
        public string Label => $"{Name} {Code}";
        #endregion

        // Hala – relacja wymagana
        [Display(Name = "Hala:")]
        public int HallId { get; set; }
        public Hall Hall { get; set; } = null!;

        // Zgłoszenia awarii maszyny
        public ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();

        // Operatorzy pracujący na tym stanowisku
        public ICollection<AppUser> Operators { get; set; } = new List<AppUser>();
    }
}
