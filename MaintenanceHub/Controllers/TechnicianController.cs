using MaintenanceHub.Data;
using MaintenanceHub.Helpers;
using MaintenanceHub.Models;
using MaintenanceHub.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceHub.Controllers
{
    // Stanowisko robocze serwisanta utrzymania ruchu (UR)
    [Authorize(Roles = Roles.Technician)]
    public class TechnicianController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<AppUser> _userManager;

        public TechnicianController(ApplicationDbContext db, UserManager<AppUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // GET: Technician – pulpit serwisanta
        public async Task<IActionResult> Index()
        {
            var me = await CurrentUserAsync();
            if (me == null) return Challenge();

            var monthStart = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var vm = new TechnicianDashboardViewModel { Technician = me };

            vm.NewTickets = await AwaitingQuery(me)
                .OrderBy(t => t.Priority).ThenBy(t => t.ReportedAt)
                .Take(4)
                .ToListAsync();
            vm.NewCount = await AwaitingQuery(me).CountAsync();
            vm.CriticalNew = await AwaitingQuery(me).CountAsync(t => t.Priority == TicketPriority.Critical);

            vm.MyTasks = await MyTasksQuery(me.Id)
                .OrderBy(t => t.Priority).ThenBy(t => t.ReportedAt)
                .ToListAsync();
            var working = vm.MyTasks.Where(t => t.Status != TicketStatus.AwaitingParts).ToList();
            vm.MyActive = working.Count;
            var current = working.FirstOrDefault(t => t.Status == TicketStatus.InRepair) ?? working.FirstOrDefault();
            vm.MyActiveHint = current == null ? "Brak zadań w toku" : $"{current.Machine.Label} – {current.Status.GetShortName().ToLower()}";

            var parts = vm.MyTasks.Where(t => t.Status == TicketStatus.AwaitingParts).ToList();
            vm.WaitingParts = parts.Count;
            vm.WaitingPartsHint = parts.Count == 0 ? "Brak wstrzymanych napraw" : string.Join(", ", parts.Select(t => t.Machine.Label));

            var repaired = await _db.Tickets
                .Where(t => t.TechnicianId == me.Id && t.RepairEndedAt >= monthStart && t.RepairStartedAt != null)
                .Select(t => new { t.RepairStartedAt, t.RepairEndedAt })
                .ToListAsync();
            vm.RepairedThisMonth = repaired.Count;
            if (repaired.Count > 0)
            {
                vm.AvgRepairMinutes = repaired.Average(r => (r.RepairEndedAt!.Value - r.RepairStartedAt!.Value).TotalMinutes);
            }

            return View(vm);
        }

        // GET: Technician/NewTickets – zgłoszenia oczekujące na reakcję serwisu (SLA)
        public async Task<IActionResult> NewTickets(bool allPlants = false)
        {
            var me = await CurrentUserAsync();
            if (me == null) return Challenge();

            ViewBag.AllPlants = allPlants;
            ViewBag.PlantName = me.Plant?.Name;
            var tickets = await AwaitingQuery(me, allPlants)
                .OrderBy(t => t.Priority).ThenBy(t => t.ReportedAt)
                .ToListAsync();
            return View(tickets);
        }

        // GET: Technician/MyTasks – moje aktywne zadania
        public async Task<IActionResult> MyTasks()
        {
            var me = await CurrentUserAsync();
            if (me == null) return Challenge();

            var tickets = await MyTasksQuery(me.Id)
                .OrderBy(t => t.Priority).ThenBy(t => t.ReportedAt)
                .ToListAsync();
            return View(tickets);
        }

        // GET: Technician/History – historia moich napraw
        public async Task<IActionResult> History(string? q, int page = 1)
        {
            var me = await CurrentUserAsync();
            if (me == null) return Challenge();

            const int pageSize = 15;
            var query = _db.Tickets
                .Include(t => t.Machine).ThenInclude(m => m.Hall).ThenInclude(h => h.Plant)
                .Include(t => t.Category)
                .Where(t => t.TechnicianId == me.Id &&
                            (t.Status == TicketStatus.Repaired || t.Status == TicketStatus.Closed));
            if (!string.IsNullOrWhiteSpace(q))
            {
                var s = q.Trim().TrimStart('#');
                query = query.Where(t => t.Number.Contains(s) || t.Machine.Code.Contains(s) ||
                                         t.Machine.Name.Contains(s) || (t.ActionsTaken ?? "").Contains(s));
            }

            var total = await query.CountAsync();
            var pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            page = Math.Clamp(page, 1, pages);

            ViewBag.Q = q;
            ViewBag.Page = page;
            ViewBag.Pages = pages;
            ViewBag.Total = total;
            var tickets = await query
                .OrderByDescending(t => t.RepairEndedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();
            return View(tickets);
        }

        // GET: Technician/Documentation – dokumentacja DTR maszyn
        public async Task<IActionResult> Documentation(string? q)
        {
            var query = _db.Machines.Include(m => m.Hall).ThenInclude(h => h.Plant).AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
            {
                var s = q.Trim();
                query = query.Where(m => m.Code.Contains(s) || m.Name.Contains(s) ||
                                         (m.Manufacturer ?? "").Contains(s) || (m.Model ?? "").Contains(s));
            }
            ViewBag.Q = q;
            var machines = await query.OrderBy(m => m.DocumentationFile == null).ThenBy(m => m.Code).ToListAsync();
            return View(machines);
        }

        // POST: Technician/ToggleDuty – zmiana statusu dyżuru
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleDuty(string? returnUrl)
        {
            var me = await _userManager.GetUserAsync(User);
            if (me == null) return Challenge();

            me.IsOnDuty = !me.IsOnDuty;
            await _userManager.UpdateAsync(me);
            this.Toast(me.IsOnDuty ? "success" : "warning",
                me.IsOnDuty ? "Dyżur aktywny" : "Dyżur zakończony",
                me.IsOnDuty ? "Jesteś dostępny dla nowych zgłoszeń." : "Nie będziesz widoczny jako dostępny serwisant.");
            return this.RedirectLocal(returnUrl, nameof(Index));
        }

        private async Task<AppUser?> CurrentUserAsync()
        {
            var id = _userManager.GetUserId(User);
            return await _db.Users.Include(u => u.Plant).FirstOrDefaultAsync(u => u.Id == id);
        }

        // Zgłoszenia nowe (w zakładzie serwisanta) oraz przydzielone serwisantowi do przyjęcia
        private IQueryable<Ticket> AwaitingQuery(AppUser me, bool allPlants = false)
        {
            var query = _db.Tickets
                .Include(t => t.Machine).ThenInclude(m => m.Hall).ThenInclude(h => h.Plant)
                .Include(t => t.Category)
                .Include(t => t.Reporter)
                .Where(t => (t.Status == TicketStatus.New && t.TechnicianId == null) ||
                            (t.Status == TicketStatus.AwaitingAcceptance && t.TechnicianId == me.Id) ||
                            (t.Status == TicketStatus.New && t.TechnicianId == me.Id));
            if (!allPlants && me.PlantId.HasValue)
            {
                query = query.Where(t => t.Machine.Hall.PlantId == me.PlantId || t.TechnicianId == me.Id);
            }
            return query;
        }

        private IQueryable<Ticket> MyTasksQuery(string userId) => _db.Tickets
            .Include(t => t.Machine).ThenInclude(m => m.Hall).ThenInclude(h => h.Plant)
            .Include(t => t.Category)
            .Include(t => t.Events)
            .Where(t => t.TechnicianId == userId &&
                        (t.Status == TicketStatus.Accepted || t.Status == TicketStatus.Diagnosis ||
                         t.Status == TicketStatus.InRepair || t.Status == TicketStatus.AwaitingParts));
    }
}
