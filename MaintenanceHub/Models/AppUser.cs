using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MaintenanceHub.Models
{
    // Użytkownik systemu – rozszerza IdentityUser o dane osobowe (moduł 3)
    public class AppUser : IdentityUser
    {
        // Jawne klasy liter (zamiast \p{Lu}) działają identycznie w C# i w walidacji JavaScript
        [Display(Name = "Imię:")]
        [MaxLength(20, ErrorMessage = "Imię nie może być dłuższe niż 20 znaków.")]
        [RegularExpression(@"^[A-ZĄĆĘŁŃÓŚŹŻ][a-ząćęłńóśźż]+$",
            ErrorMessage = "Imię powinno zaczynać się wielką literą i zawierać tylko litery.")]
        public string? FirstName { get; set; }

        [Display(Name = "Nazwisko:")]
        [MaxLength(50, ErrorMessage = "Nazwisko nie może być dłuższe niż 50 znaków.")]
        [RegularExpression(@"^[A-ZĄĆĘŁŃÓŚŹŻ][a-ząćęłńóśźż]+(?:-[A-ZĄĆĘŁŃÓŚŹŻ][a-ząćęłńóśźż]*)?$",
            ErrorMessage = "Nazwisko powinno zaczynać się wielką literą i zawierać tylko litery; dopuszczalny jest łącznik.")]
        public string? LastName { get; set; }

        #region dodatkowe pola nieodwzorowywane w bazie
        [NotMapped]
        [Display(Name = "Imię i nazwisko:")]
        public string FullName
        {
            get
            {
                if (string.IsNullOrWhiteSpace(FirstName) &&
                    string.IsNullOrWhiteSpace(LastName))
                {
                    return UserName ?? "Nie podano";
                }
                return $"{FirstName} {LastName}".Trim();
            }
        }

        // Skrócony zapis „P. Kowalski” używany w tabelach
        [NotMapped]
        public string ShortName =>
            string.IsNullOrWhiteSpace(FirstName) || string.IsNullOrWhiteSpace(LastName)
                ? FullName
                : $"{FirstName[0]}. {LastName}";

        // Inicjały do awatara w menu bocznym (np. „AD”)
        [NotMapped]
        public string Initials
        {
            get
            {
                var first = string.IsNullOrWhiteSpace(FirstName) ? "" : FirstName.Substring(0, 1);
                var last = string.IsNullOrWhiteSpace(LastName) ? "" : LastName.Substring(0, 1);
                var initials = (first + last).ToUpperInvariant();
                return initials.Length > 0 ? initials : (UserName ?? "?").Substring(0, 1).ToUpperInvariant();
            }
        }
        #endregion

        [Display(Name = "Stanowisko / funkcja:")]
        [MaxLength(60, ErrorMessage = "Opis stanowiska nie może przekraczać 60 znaków.")]
        public string? JobTitle { get; set; }

        [Display(Name = "Informacja o użytkowniku:")]
        [MaxLength(800, ErrorMessage = "Opis nie może przekraczać 800 znaków.")]
        [DataType(DataType.MultilineText)]
        public string? Information { get; set; }

        [Display(Name = "Zdjęcie profilowe:")]
        [MaxLength(128)]
        [FileExtensions(Extensions = ".jpg,.png,.gif",
            ErrorMessage = "Dozwolone rozszerzenia plików to: .jpg, .png, .gif.")]
        public string? Photo { get; set; }

        [Display(Name = "Dyżur aktywny")]
        public bool IsOnDuty { get; set; }

        // Zakład, w którym pracuje użytkownik – relacja opcjonalna
        [Display(Name = "Zakład:")]
        public int? PlantId { get; set; }
        public Plant? Plant { get; set; }

        // Stanowisko pracy operatora (maszyna) – relacja opcjonalna
        [Display(Name = "Stanowisko (maszyna):")]
        public int? MachineId { get; set; }
        public Machine? Workstation { get; set; }

        // Zgłoszenia utworzone przez użytkownika
        public ICollection<Ticket> ReportedTickets { get; set; } = new List<Ticket>();

        // Zgłoszenia przypisane serwisantowi
        public ICollection<Ticket> AssignedTickets { get; set; } = new List<Ticket>();

        // Wpisy w historii zgłoszeń wykonane przez użytkownika
        public ICollection<TicketEvent> TicketEvents { get; set; } = new List<TicketEvent>();
    }
}
