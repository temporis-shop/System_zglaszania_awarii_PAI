using System.ComponentModel.DataAnnotations;

namespace MaintenanceHub.Models
{
    // Cykl życia zgłoszenia awarii (9 stanów zgodnie ze standardem CMMS z projektu Figma)
    public enum TicketStatus
    {
        [Display(Name = "Nowe zgłoszenie", ShortName = "Nowe")]
        New = 1,
        [Display(Name = "Oczekuje na przyjęcie", ShortName = "Oczekuje")]
        AwaitingAcceptance = 2,
        [Display(Name = "Przyjęte do realizacji", ShortName = "Przyjęte")]
        Accepted = 3,
        [Display(Name = "W trakcie diagnozy", ShortName = "Diagnoza")]
        Diagnosis = 4,
        [Display(Name = "W trakcie naprawy", ShortName = "W naprawie")]
        InRepair = 5,
        [Display(Name = "Oczekuje na części", ShortName = "Ocz. części")]
        AwaitingParts = 6,
        [Display(Name = "Naprawione (Weryfikacja)", ShortName = "Naprawione")]
        Repaired = 7,
        [Display(Name = "Zamknięte archiwalne", ShortName = "Zamknięte")]
        Closed = 8,
        [Display(Name = "Odrzucone", ShortName = "Odrzucone")]
        Rejected = 9
    }

    // Priorytety zgłoszeń P1–P4
    public enum TicketPriority
    {
        [Display(Name = "Krytyczny (P1)", ShortName = "Krytyczny")]
        Critical = 1,
        [Display(Name = "Wysoki (P2)", ShortName = "Wysoki")]
        High = 2,
        [Display(Name = "Normalny (P3)", ShortName = "Normalny")]
        Normal = 3,
        [Display(Name = "Niski (P4)", ShortName = "Niski")]
        Low = 4
    }

    // Stan operacyjny maszyny
    public enum MachineState
    {
        [Display(Name = "Praca normalna (Online)", ShortName = "Online")]
        Online = 1,
        [Display(Name = "Awaria / Stop awaryjny", ShortName = "Awaria")]
        Breakdown = 2,
        [Display(Name = "Planowy przegląd TPM", ShortName = "Przegląd TPM")]
        Maintenance = 3,
        [Display(Name = "Wyłączona z ruchu", ShortName = "Wyłączona")]
        Disabled = 4
    }

    // Rodzaj zdjęcia w dokumentacji zgłoszenia
    public enum PhotoKind
    {
        [Display(Name = "Przed naprawą")]
        BeforeRepair = 1,
        [Display(Name = "Panel HMI")]
        HmiPanel = 2,
        [Display(Name = "Po naprawie")]
        AfterRepair = 3,
        [Display(Name = "Inne")]
        Other = 4
    }

    // Ocena jakości naprawy przy odbiorze (jak typ Rating z modułu 3)
    public enum Rating
    {
        [Display(Name = "Nieprzydatna")]
        Useless = 1,
        [Display(Name = "Słaba")]
        Poor = 2,
        [Display(Name = "Przeciętna")]
        Average = 3,
        [Display(Name = "Dobra")]
        Good = 4,
        [Display(Name = "Świetna")]
        Excellent = 5
    }

    // Typ wpisu w historii zgłoszenia (Audit Trail)
    public enum TicketEventType
    {
        Created = 1,
        Notification = 2,
        Assigned = 3,
        Accepted = 4,
        Diagnosis = 5,
        RepairStarted = 6,
        AwaitingParts = 7,
        Resumed = 8,
        Repaired = 9,
        Closed = 10,
        Rejected = 11,
        Photo = 12,
        Note = 13
    }
}
