namespace MaintenanceHub.Models.ViewModels
{
    // Pulpit główny administratora
    public class DashboardViewModel
    {
        public int? PlantId { get; set; }
        public List<Plant> Plants { get; set; } = new();

        public int TotalThisYear { get; set; }
        public int NewToAccept { get; set; }
        public int CriticalActive { get; set; }
        public string CriticalHint { get; set; } = string.Empty;
        public int InRepair { get; set; }
        public int TechniciansBusy { get; set; }
        public int RepairedThisMonth { get; set; }
        public int? RepairedChangePercent { get; set; }
        public double? AvgReactionMinutes { get; set; }
        public int ReactionTargetMinutes { get; set; } = 25;

        public List<Plant> ChartPlants { get; set; } = new();
        public List<MonthBar> Months { get; set; } = new();
        public List<CategoryShare> Categories { get; set; } = new();
        public List<MachineAlert> TopMachines { get; set; } = new();
        public List<Ticket> RecentTickets { get; set; } = new();

        public int ChartMax => Months.Count == 0 ? 1 : Math.Max(1, Months.SelectMany(m => m.PerPlant).DefaultIfEmpty(1).Max());
    }

    public class MonthBar
    {
        public string Label { get; set; } = string.Empty;
        public int Total { get; set; }
        public List<int> PerPlant { get; set; } = new();
    }

    public class CategoryShare
    {
        public string Name { get; set; } = string.Empty;
        public string Color { get; set; } = "#2563EB";
        public int Count { get; set; }
        public int Percent { get; set; }
    }

    public class MachineAlert
    {
        public Machine Machine { get; set; } = null!;
        public int Count { get; set; }
        public double DowntimeHours { get; set; }
    }

    // Stanowisko robocze serwisanta
    public class TechnicianDashboardViewModel
    {
        public AppUser Technician { get; set; } = null!;
        public int NewCount { get; set; }
        public int CriticalNew { get; set; }
        public int MyActive { get; set; }
        public string? MyActiveHint { get; set; }
        public int WaitingParts { get; set; }
        public string? WaitingPartsHint { get; set; }
        public int RepairedThisMonth { get; set; }
        public double? AvgRepairMinutes { get; set; }
        public List<Ticket> NewTickets { get; set; } = new();
        public List<Ticket> MyTasks { get; set; } = new();
    }

    // Strona główna operatora
    public class OperatorHomeViewModel
    {
        public AppUser Operator { get; set; } = null!;
        public Machine? Workstation { get; set; }
        public List<Ticket> Active { get; set; } = new();
        public List<Ticket> RecentClosed { get; set; } = new();
        public Dictionary<int, string> LastActivity { get; set; } = new();
    }

    // Lista serwisantów z obciążeniem
    public class TechnicianStat
    {
        public AppUser User { get; set; } = null!;
        public string? PlantName { get; set; }
        public int Active { get; set; }
        public int RepairedThisMonth { get; set; }
        public double? AvgRepairMinutes { get; set; }
        public double? AvgRating { get; set; }
        public string? CurrentTask { get; set; }
    }

    // Raporty
    public class ReportsViewModel
    {
        public int Months { get; set; } = 6;
        public DateTime From { get; set; }
        public int Total { get; set; }
        public int Closed { get; set; }
        public double? AvgReactionMinutes { get; set; }
        public double? AvgRepairMinutes { get; set; }
        public double DowntimeHours { get; set; }
        public List<ReportRow> ByCategory { get; set; } = new();
        public List<ReportRow> ByPriority { get; set; } = new();
        public List<ReportRow> ByMachine { get; set; } = new();
        public List<ReportRow> ByTechnician { get; set; } = new();
        public List<ReportRow> ByMonth { get; set; } = new();
    }

    public class ReportRow
    {
        public string Label { get; set; } = string.Empty;
        public string? Sub { get; set; }
        public string? Color { get; set; }
        public int Count { get; set; }
        public int Percent { get; set; }
        public double? AvgRepairMinutes { get; set; }
        public double? DowntimeHours { get; set; }
    }
}
