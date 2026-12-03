using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace MaintenanceHub.Models.ViewModels
{
    // Formularz tworzenia i edycji użytkownika przez administratora
    public class UserFormViewModel
    {
        public string? Id { get; set; }

        [Required(ErrorMessage = "Proszę podać imię.")]
        [Display(Name = "Imię")]
        [MaxLength(20, ErrorMessage = "Imię nie może być dłuższe niż 20 znaków.")]
        [RegularExpression(@"^[A-ZĄĆĘŁŃÓŚŹŻ][a-ząćęłńóśźż]+$",
            ErrorMessage = "Imię powinno zaczynać się wielką literą i zawierać tylko litery.")]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Proszę podać nazwisko.")]
        [Display(Name = "Nazwisko")]
        [MaxLength(50, ErrorMessage = "Nazwisko nie może być dłuższe niż 50 znaków.")]
        [RegularExpression(@"^[A-ZĄĆĘŁŃÓŚŹŻ][a-ząćęłńóśźż]+(?:-[A-ZĄĆĘŁŃÓŚŹŻ][a-ząćęłńóśźż]*)?$",
            ErrorMessage = "Nazwisko powinno zaczynać się wielką literą i zawierać tylko litery; dopuszczalny jest łącznik.")]
        public string LastName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Proszę podać adres e-mail.")]
        [EmailAddress(ErrorMessage = "Niepoprawny adres e-mail.")]
        [Display(Name = "Adres e-mail (login)")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Hasło")]
        [DataType(DataType.Password)]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Hasło musi mieć co najmniej 8 znaków.")]
        public string? Password { get; set; }

        [Required(ErrorMessage = "Wybierz rolę użytkownika.")]
        [Display(Name = "Rola w systemie")]
        public string Role { get; set; } = Roles.Operator;

        [Display(Name = "Stanowisko / funkcja")]
        [MaxLength(60, ErrorMessage = "Opis stanowiska nie może przekraczać 60 znaków.")]
        public string? JobTitle { get; set; }

        [Display(Name = "Zakład")]
        public int? PlantId { get; set; }

        [Display(Name = "Stanowisko pracy (maszyna operatora)")]
        public int? MachineId { get; set; }

        [Display(Name = "Dyżur aktywny (serwisant)")]
        public bool IsOnDuty { get; set; }

        [Display(Name = "Zdjęcie / awatar")]
        public string? Photo { get; set; }

        [Display(Name = "Informacja o użytkowniku")]
        [MaxLength(800, ErrorMessage = "Opis nie może przekraczać 800 znaków.")]
        [DataType(DataType.MultilineText)]
        public string? Information { get; set; }

        public List<SelectListItem> RoleList { get; set; } = new();
        public List<SelectListItem> PlantList { get; set; } = new();
        public List<SelectListItem> MachineList { get; set; } = new();
        public List<SelectListItem> PhotoList { get; set; } = new();
    }
}
