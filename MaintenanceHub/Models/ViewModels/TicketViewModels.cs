using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace MaintenanceHub.Models.ViewModels
{
    // Rejestr zgłoszeń z filtrami, zakładkami statusów i stronicowaniem
    public class TicketListViewModel
    {
        public List<Ticket> Tickets { get; set; } = new();

        public string Tab { get; set; } = "all";
        public string? Q { get; set; }
        public int? PlantId { get; set; }
        public int? HallId { get; set; }
        public int? CategoryId { get; set; }
        public TicketPriority? Priority { get; set; }
        public string? TechnicianId { get; set; }

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int TotalCount { get; set; }
        public int TotalPages { get; set; } = 1;

        public Dictionary<string, int> TabCounts { get; set; } = new();

        public List<SelectListItem> Plants { get; set; } = new();
        public List<SelectListItem> Halls { get; set; } = new();
        public List<SelectListItem> Categories { get; set; } = new();
        public List<SelectListItem> Technicians { get; set; } = new();

        public bool HasFilters => !string.IsNullOrWhiteSpace(Q) || PlantId.HasValue || HallId.HasValue ||
                                  CategoryId.HasValue || Priority.HasValue || !string.IsNullOrEmpty(TechnicianId);

        // Parametry filtrów do budowania linków (zakładki, strony, eksport)
        public Dictionary<string, string> RouteValues(string? tab = null, int? page = null)
        {
            var values = new Dictionary<string, string?>
            {
                ["tab"] = tab ?? Tab,
                ["q"] = Q,
                ["plantId"] = PlantId?.ToString(),
                ["hallId"] = HallId?.ToString(),
                ["categoryId"] = CategoryId?.ToString(),
                ["priority"] = Priority?.ToString(),
                ["technicianId"] = TechnicianId,
                ["page"] = (page ?? 1).ToString()
            };
            return values.Where(v => !string.IsNullOrEmpty(v.Value))
                         .ToDictionary(v => v.Key, v => v.Value!);
        }
    }

    // Formularz zgłoszenia awarii (ekran operatora / mobilny)
    public class TicketCreateViewModel
    {
        [Required(ErrorMessage = "Musisz wskazać konkretną maszynę!")]
        [Display(Name = "Urządzenie / maszyna")]
        public int? MachineId { get; set; }

        [Required(ErrorMessage = "Wybierz kategorię usterki.")]
        [Display(Name = "Kategoria usterki")]
        public int? CategoryId { get; set; }

        [Required(ErrorMessage = "Opisz objawy awarii.")]
        [StringLength(1000, MinimumLength = 10, ErrorMessage = "Opis musi mieć od 10 do 1000 znaków.")]
        [Display(Name = "Opisz objawy awarii")]
        [DataType(DataType.MultilineText)]
        public string Description { get; set; } = string.Empty;

        [Required(ErrorMessage = "Wybierz priorytet zgłoszenia.")]
        [Display(Name = "Priorytet zgłoszenia")]
        public TicketPriority? Priority { get; set; } = TicketPriority.Normal;

        [Display(Name = "Zdjęcia z miejsca zdarzenia (opcjonalnie)")]
        public List<IFormFile>? Photos { get; set; }

        // Dane do formularza
        public Machine? SelectedMachine { get; set; }
        public List<SelectListItem> Machines { get; set; } = new();
        public List<FailureCategory> Categories { get; set; } = new();
    }

    // Protokół naprawy i zamknięcia zgłoszenia (wypełnia serwisant)
    public class RepairProtocolViewModel
    {
        public int TicketId { get; set; }

        [Display(Name = "Rozpoznana przyczyna awarii")]
        [StringLength(500, ErrorMessage = "Opis przyczyny nie może przekraczać 500 znaków.")]
        public string? RootCause { get; set; }

        [Display(Name = "Wykonane czynności naprawcze")]
        [StringLength(1000, ErrorMessage = "Opis czynności nie może przekraczać 1000 znaków.")]
        public string? ActionsTaken { get; set; }

        [Display(Name = "Wymienione części zamienne")]
        [StringLength(255, ErrorMessage = "Lista części nie może przekraczać 255 znaków.")]
        public string? ReplacedParts { get; set; }

        [Display(Name = "Pobrano z magazynu")]
        [StringLength(100, ErrorMessage = "Nazwa magazynu nie może przekraczać 100 znaków.")]
        public string? PartsSource { get; set; }

        [Display(Name = "Czas rozpoczęcia naprawy")]
        [DataType(DataType.DateTime)]
        public DateTime? RepairStartedAt { get; set; }

        [Display(Name = "Czas zakończenia naprawy")]
        [DataType(DataType.DateTime)]
        public DateTime? RepairEndedAt { get; set; }

        [Display(Name = "Urządzenie wróciło do pełnej sprawności operacyjnej")]
        public bool OperationalAfterRepair { get; set; } = true;

        // „draft” – zapis wersji roboczej, „complete” – zakończenie naprawy
        public string? SubmitAction { get; set; } = "draft";
    }

    // Szczegóły zgłoszenia + uprawnienia do akcji
    public class TicketDetailsViewModel
    {
        public Ticket Ticket { get; set; } = null!;
        public RepairProtocolViewModel Protocol { get; set; } = new();
        public List<SelectListItem> Technicians { get; set; } = new();

        public bool CanAccept { get; set; }
        public bool CanWork { get; set; }
        public bool CanClose { get; set; }
        public bool CanAssign { get; set; }
        public bool CanReject { get; set; }
        public bool CanUpload { get; set; }
        public bool ShowProtocol => CanWork || Ticket.Status == TicketStatus.Repaired || Ticket.Status == TicketStatus.Closed;
    }
}
