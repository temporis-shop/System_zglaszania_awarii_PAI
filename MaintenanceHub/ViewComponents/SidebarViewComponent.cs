using MaintenanceHub.Data;
using MaintenanceHub.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceHub.ViewComponents
{
    public class NavItem
    {
        public string Label { get; set; } = string.Empty;
        public string Icon { get; set; } = "bi-circle";
        public string Url { get; set; } = "#";
        public bool Active { get; set; }
        public int Badge { get; set; }
        public bool BadgeLight { get; set; }
        public bool Cta { get; set; }
    }

    public class SidebarModel
    {
        public string Subtitle { get; set; } = string.Empty;
        public List<NavItem> Items { get; set; } = new();
        public List<NavItem> BottomItems { get; set; } = new();
    }

    // Menu boczne i dolny pasek nawigacji zależne od roli użytkownika
    public class SidebarViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<AppUser> _userManager;

        public SidebarViewComponent(ApplicationDbContext db, UserManager<AppUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var model = new SidebarModel();
            var userId = _userManager.GetUserId(UserClaimsPrincipal);
            var route = ViewContext.RouteData.Values;
            var controller = route["controller"]?.ToString() ?? string.Empty;
            var action = route["action"]?.ToString() ?? string.Empty;
            var isIdentityArea = string.Equals(route["area"]?.ToString(), "Identity", StringComparison.OrdinalIgnoreCase);
            var profileUrl = Url.Page("/Account/Manage/Index", new { area = "Identity" }) ?? "#";

            NavItem Item(string label, string icon, string act, string ctrl, bool matchWholeController = false) => new NavItem
            {
                Label = label,
                Icon = icon,
                Url = Url.Action(act, ctrl, new { area = "" }) ?? "#",
                Active = !isIdentityArea &&
                         string.Equals(controller, ctrl, StringComparison.OrdinalIgnoreCase) &&
                         (matchWholeController || string.Equals(action, act, StringComparison.OrdinalIgnoreCase))
            };

            NavItem Profile(string label) => new NavItem
            {
                Label = label,
                Icon = "bi-person-circle",
                Url = profileUrl,
                Active = isIdentityArea
            };

            if (UserClaimsPrincipal.IsInRole(Roles.Admin))
            {
                model.Subtitle = "System CMMS • Centrala";
                var newCount = await _db.Tickets.CountAsync(t =>
                    t.Status == TicketStatus.New || t.Status == TicketStatus.AwaitingAcceptance);

                var tickets = Item("Zgłoszenia", "bi-lightning-charge", "Index", "Tickets", true);
                tickets.Badge = newCount;
                model.Items = new List<NavItem>
                {
                    Item("Dashboard", "bi-speedometer2", "Index", "Dashboard", true),
                    tickets,
                    Item("Zakłady", "bi-buildings", "Index", "Plants", true),
                    Item("Urządzenia", "bi-gear-wide-connected", "Index", "Machines", true),
                    Item("Katalog awarii", "bi-journal-bookmark", "Index", "Categories", true),
                    Item("Serwisanci", "bi-tools", "Index", "Technicians", true),
                    Item("Użytkownicy", "bi-people", "Index", "Users", true),
                    Item("Raporty", "bi-bar-chart-line", "Index", "Reports", true),
                    new NavItem { Label = "Ustawienia", Icon = "bi-sliders", Url = profileUrl, Active = isIdentityArea }
                };

                var bottomTickets = Item("Zgłoszenia", "bi-lightning-charge", "Index", "Tickets", true);
                bottomTickets.Badge = newCount;
                model.BottomItems = new List<NavItem>
                {
                    Item("Pulpit", "bi-speedometer2", "Index", "Dashboard", true),
                    bottomTickets,
                    Item("Raporty", "bi-bar-chart-line", "Index", "Reports", true),
                    Profile("Profil")
                };
            }
            else if (UserClaimsPrincipal.IsInRole(Roles.Technician))
            {
                model.Subtitle = "Panel Technika Serwisu";
                var me = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
                var plantId = me?.PlantId;

                var newCount = await _db.Tickets.CountAsync(t =>
                    ((t.Status == TicketStatus.New && (t.TechnicianId == null || t.TechnicianId == userId)) ||
                     (t.Status == TicketStatus.AwaitingAcceptance && t.TechnicianId == userId)) &&
                    (plantId == null || t.Machine.Hall.PlantId == plantId || t.TechnicianId == userId));
                var taskCount = await _db.Tickets.CountAsync(t => t.TechnicianId == userId &&
                    t.Status >= TicketStatus.Accepted && t.Status <= TicketStatus.AwaitingParts);

                var newItem = Item("Nowe zgłoszenia", "bi-lightning-charge", "NewTickets", "Technician");
                newItem.Badge = newCount;
                var tasksItem = Item("Moje zadania", "bi-wrench-adjustable", "MyTasks", "Technician");
                tasksItem.Badge = taskCount;
                var allItem = Item("Wszystkie zgłoszenia", "bi-clipboard-data", "Index", "Tickets", true);
                if (string.Equals(controller, "Tickets", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(action, "Index", StringComparison.OrdinalIgnoreCase))
                {
                    allItem.Active = false;
                }

                model.Items = new List<NavItem>
                {
                    Item("Dashboard", "bi-speedometer2", "Index", "Technician"),
                    newItem,
                    tasksItem,
                    allItem,
                    Item("Historia napraw", "bi-clock-history", "History", "Technician"),
                    Item("Dokumentacja DTR", "bi-file-earmark-pdf", "Documentation", "Technician")
                };

                var bottomNew = Item("Nowe", "bi-lightning-charge", "NewTickets", "Technician");
                bottomNew.Badge = newCount;
                var bottomTasks = Item("Zadania", "bi-wrench-adjustable", "MyTasks", "Technician");
                bottomTasks.Badge = taskCount;
                model.BottomItems = new List<NavItem>
                {
                    Item("Pulpit", "bi-speedometer2", "Index", "Technician"),
                    bottomNew,
                    bottomTasks,
                    Profile("Profil")
                };
            }
            else
            {
                model.Subtitle = "Panel Operatora Produkcji";
                var openCount = await _db.Tickets.CountAsync(t => t.ReporterId == userId && t.Status <= TicketStatus.Repaired);

                var report = Item("Zgłoś awarię", "bi-lightning-charge", "Create", "Tickets");
                report.Cta = true;
                var mine = Item("Moje zgłoszenia", "bi-clipboard-check", "MyTickets", "Operator");
                mine.Badge = openCount;
                mine.BadgeLight = true;

                model.Items = new List<NavItem>
                {
                    Item("Strona główna", "bi-house-door", "Index", "Operator"),
                    report,
                    mine,
                    Item("Historia zgłoszeń", "bi-folder2-open", "History", "Operator"),
                    Item("Pomoc i instrukcje", "bi-question-circle", "Help", "Operator")
                };

                var bottomMine = Item("Moje", "bi-clipboard-check", "MyTickets", "Operator");
                bottomMine.Badge = openCount;
                model.BottomItems = new List<NavItem>
                {
                    Item("Pulpit", "bi-house-door", "Index", "Operator"),
                    Item("Zgłoś awarię", "bi-lightning-charge", "Create", "Tickets"),
                    bottomMine,
                    Profile("Profil")
                };
            }

            return View(model);
        }
    }
}
