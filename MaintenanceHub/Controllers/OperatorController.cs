using MaintenanceHub.Data;
using MaintenanceHub.Models;
using MaintenanceHub.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceHub.Controllers
{
    // Panel operatora produkcji
    [Authorize(Roles = Roles.Operator)]
    public class OperatorController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly UserManager<AppUser> _userManager;

        public OperatorController(ApplicationDbContext db, UserManager<AppUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // GET: Operator – strona główna
        public async Task<IActionResult> Index()
        {
            var me = await CurrentUserAsync();
            if (me == null) return Challenge();

            var vm = new OperatorHomeViewModel { Operator = me, Workstation = me.Workstation };

            vm.Active = await TicketsQuery()
                .Where(t => t.ReporterId == me.Id && t.Status <= TicketStatus.Repaired)
                .OrderBy(t => t.Status == TicketStatus.Repaired)
                .ThenBy(t => t.Priority)
                .ThenByDescending(t => t.ReportedAt)
                .ToListAsync();

            // Ostatni wpis w historii każdego aktywnego zgłoszenia (np. „Rozpoczęcie wymiany przewodu”)
            var ids = vm.Active.Select(t => t.TicketId).ToList();
            var events = await _db.TicketEvents
                .Where(e => ids.Contains(e.TicketId) && e.Type != TicketEventType.Notification)
                .Select(e => new { e.TicketId, e.Title, e.CreatedAt })
                .ToListAsync();
            vm.LastActivity = events
                .GroupBy(e => e.TicketId)
                .ToDictionary(g => g.Key, g => g.OrderByDescending(e => e.CreatedAt).First().Title);

            var closedQuery = TicketsQuery().Where(t => t.Status == TicketStatus.Closed);
            closedQuery = me.MachineId.HasValue
                ? closedQuery.Where(t => t.MachineId == me.MachineId)
                : closedQuery.Where(t => t.ReporterId == me.Id);
            vm.RecentClosed = await closedQuery
                .OrderByDescending(t => t.ClosedAt)
                .Take(3)
                .ToListAsync();

            return View(vm);
        }

        // GET: Operator/MyTickets – wszystkie moje zgłoszenia
        public async Task<IActionResult> MyTickets(string filter = "open")
        {
            var me = await CurrentUserAsync();
            if (me == null) return Challenge();

            var query = TicketsQuery().Where(t => t.ReporterId == me.Id);
            query = filter switch
            {
                "closed" => query.Where(t => t.Status == TicketStatus.Closed || t.Status == TicketStatus.Rejected),
                "all" => query,
                _ => query.Where(t => t.Status <= TicketStatus.Repaired)
            };

            ViewBag.Filter = filter;
            var tickets = await query.OrderByDescending(t => t.ReportedAt).Take(100).ToListAsync();
            return View(tickets);
        }

        // GET: Operator/History – historia zgłoszeń dla mojego stanowiska
        public async Task<IActionResult> History()
        {
            var me = await CurrentUserAsync();
            if (me == null) return Challenge();

            var query = TicketsQuery().Where(t => t.Status == TicketStatus.Closed || t.Status == TicketStatus.Rejected);
            query = me.MachineId.HasValue
                ? query.Where(t => t.MachineId == me.MachineId || t.ReporterId == me.Id)
                : query.Where(t => t.ReporterId == me.Id);

            ViewBag.Workstation = me.Workstation;
            var tickets = await query.OrderByDescending(t => t.ClosedAt).Take(50).ToListAsync();
            return View(tickets);
        }

        // GET: Operator/Help – pomoc i instrukcje
        public IActionResult Help()
        {
            return View();
        }

        private async Task<AppUser?> CurrentUserAsync()
        {
            var id = _userManager.GetUserId(User);
            return await _db.Users
                .Include(u => u.Plant)
                .Include(u => u.Workstation).ThenInclude(m => m!.Hall).ThenInclude(h => h.Plant)
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        private IQueryable<Ticket> TicketsQuery() => _db.Tickets
            .Include(t => t.Machine).ThenInclude(m => m.Hall)
            .Include(t => t.Category)
            .Include(t => t.Technician);
    }
}
