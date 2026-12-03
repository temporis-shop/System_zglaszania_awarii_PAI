using MaintenanceHub.Models;
using System.Globalization;

namespace MaintenanceHub.Helpers
{
    // Pomocnicze metody prezentacji (klasy CSS z design systemu, formatowanie czasu)
    public static class Ui
    {
        public static readonly CultureInfo Pl = CultureInfo.GetCultureInfo("pl-PL");

        public static string StatusClass(TicketStatus status) => status switch
        {
            TicketStatus.New => "st-new",
            TicketStatus.AwaitingAcceptance => "st-waiting",
            TicketStatus.Accepted => "st-accepted",
            TicketStatus.Diagnosis => "st-diagnosis",
            TicketStatus.InRepair => "st-repair",
            TicketStatus.AwaitingParts => "st-parts",
            TicketStatus.Repaired => "st-repaired",
            TicketStatus.Closed => "st-closed",
            TicketStatus.Rejected => "st-rejected",
            _ => "st-waiting"
        };

        public static string PriorityClass(TicketPriority priority) => priority switch
        {
            TicketPriority.Critical => "pr-critical",
            TicketPriority.High => "pr-high",
            TicketPriority.Normal => "pr-normal",
            _ => "pr-low"
        };

        public static string PriorityCode(TicketPriority priority) => "P" + (int)priority;

        public static string MachineStateClass(MachineState state) => state switch
        {
            MachineState.Online => "ms-online",
            MachineState.Breakdown => "ms-breakdown",
            MachineState.Maintenance => "ms-maintenance",
            _ => "ms-disabled"
        };

        // Etykieta i kolor wpisu na osi czasu zgłoszenia
        public static (string Label, string Css) EventStyle(TicketEventType type) => type switch
        {
            TicketEventType.Created => ("NOWE", "ev-new"),
            TicketEventType.Notification => ("POWIADOMIENIE", "ev-muted"),
            TicketEventType.Assigned => ("PRZYDZIELONE", "ev-accepted"),
            TicketEventType.Accepted => ("PRZYJĘTE", "ev-accepted"),
            TicketEventType.Diagnosis => ("DIAGNOZA", "ev-diagnosis"),
            TicketEventType.RepairStarted => ("W NAPRAWIE", "ev-repair"),
            TicketEventType.AwaitingParts => ("OCZ. CZĘŚCI", "ev-parts"),
            TicketEventType.Resumed => ("WZNOWIONO", "ev-repair"),
            TicketEventType.Repaired => ("NAPRAWIONE", "ev-repaired"),
            TicketEventType.Closed => ("ZAMKNIĘCIE", "ev-closed"),
            TicketEventType.Rejected => ("ODRZUCONE", "ev-rejected"),
            TicketEventType.Photo => ("ZDJĘCIE", "ev-muted"),
            _ => ("NOTATKA", "ev-muted")
        };

        // „15m temu”, „2h temu”, „wczoraj”
        public static string TimeAgo(DateTime moment)
        {
            var now = DateTime.Now;
            var diff = now - moment;
            if (diff.TotalMinutes < 1) return "przed chwilą";
            if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} min temu";
            if (moment.Date == now.Date) return $"{(int)diff.TotalHours}h temu";
            if (moment.Date == now.Date.AddDays(-1)) return "wczoraj";
            return $"{(int)Math.Ceiling((now.Date - moment.Date).TotalDays)} dni temu";
        }

        // „Dzisiaj, 08:30” / „Wczoraj, 21:10” / „17.11, 15:40”
        public static string SmartDate(DateTime moment)
        {
            var today = DateTime.Today;
            if (moment.Date == today) return $"Dzisiaj, {moment:HH:mm}";
            if (moment.Date == today.AddDays(-1)) return $"Wczoraj, {moment:HH:mm}";
            return moment.ToString("dd.MM, HH:mm", Pl);
        }

        // „37 min”, „1h 15 min”
        public static string Duration(TimeSpan? span)
        {
            if (span == null) return "—";
            var minutes = (int)Math.Round(Math.Max(0, span.Value.TotalMinutes));
            if (minutes < 60) return $"{minutes} min";
            var hours = minutes / 60;
            var rest = minutes % 60;
            if (hours >= 48) return $"{hours / 24} dni";
            return rest == 0 ? $"{hours}h" : $"{hours}h {rest} min";
        }

        public static string Minutes(double? minutes) =>
            minutes.HasValue ? $"{Math.Round(minutes.Value):0} min" : "—";

        public static string Number(int value) => value.ToString("N0", Pl);

        public static string UserPhotoUrl(string? photo, bool mini = true) =>
            string.IsNullOrWhiteSpace(photo)
                ? (mini ? "/photo/mini/user.png" : "/photo/user.png")
                : (mini ? "/photo/mini/" : "/photo/") + photo;

        public static string TicketPhotoUrl(string? fileName) =>
            string.IsNullOrWhiteSpace(fileName) ? "/img/brak.jpg" : "/img/" + fileName;

        // Kolor tła „chipa” kategorii: kolor + 10% krycia (#RRGGBB1A)
        public static string Tint(string? hex) =>
            string.IsNullOrWhiteSpace(hex) || hex.Length != 7 ? "#F1F5F9" : hex + "1A";

        public static string MonthName(DateTime month)
        {
            var name = Pl.DateTimeFormat.MonthNames[month.Month - 1];
            return name.Length > 0 ? char.ToUpper(name[0], Pl) + name.Substring(1) : name;
        }

        public static string Truncate(string? text, int length)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= length) return text ?? string.Empty;
            return text.Substring(0, length).TrimEnd() + "…";
        }
    }
}
