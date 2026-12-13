using MaintenanceHub.Data;
using MaintenanceHub.Helpers;
using MaintenanceHub.Models;
using MaintenanceHub.Models.ViewModels;
using MaintenanceHub.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Text;

namespace MaintenanceHub.Controllers
{
    // Zgłoszenia awarii: rejestr, szczegóły, obieg (przyjęcie → naprawa → odbiór)
    [Authorize]
    public class TicketsController : Controller
    {
        private const int PageSize = 10;
        private const int MaxPhotosPerTicket = 5;

        private readonly ApplicationDbContext _db;
        private readonly UserManager<AppUser> _userManager;
        private readonly TicketService _tickets;

        public TicketsController(ApplicationDbContext db, UserManager<AppUser> userManager, TicketService tickets)
        {
            _db = db;
            _userManager = userManager;
            _tickets = tickets;
        }

        #region rejestr zgłoszeń
        // GET: Tickets
        [Authorize(Roles = Roles.AdminOrTechnician)]
        public async Task<IActionResult> Index(string? tab, string? q, int? plantId, int? hallId, int? categoryId,
            TicketPriority? priority, string? technicianId, int page = 1)
        {
            var vm = new TicketListViewModel
            {
                Tab = string.IsNullOrEmpty(tab) ? "all" : tab,
                Q = q,
                PlantId = plantId,
                HallId = hallId,
                CategoryId = categoryId,
                Priority = priority,
                TechnicianId = technicianId,
                PageSize = PageSize
            };

            var filtered = ApplyFilters(TicketsWithDetails(), vm);

            foreach (var key in new[] { "all", "new", "critical", "repair", "parts", "repaired", "closed" })
            {
                vm.TabCounts[key] = await ApplyTab(filtered, key).CountAsync();
            }

            var query = ApplyTab(filtered, vm.Tab);
            vm.TotalCount = await query.CountAsync();
            vm.TotalPages = Math.Max(1, (int)Math.Ceiling(vm.TotalCount / (double)PageSize));
            vm.Page = Math.Clamp(page, 1, vm.TotalPages);
            vm.Tickets = await query
                .OrderByDescending(t => t.ReportedAt)
                .Skip((vm.Page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            await FillFilterListsAsync(vm);
            return View(vm);
        }

        // GET: Tickets/Export – eksport bieżącego widoku do pliku CSV (Excel)
        [Authorize(Roles = Roles.AdminOrTechnician)]
        public async Task<IActionResult> Export(string? tab, string? q, int? plantId, int? hallId, int? categoryId,
            TicketPriority? priority, string? technicianId)
        {
            var filters = new TicketListViewModel
            {
                Q = q, PlantId = plantId, HallId = hallId, CategoryId = categoryId,
                Priority = priority, TechnicianId = technicianId
            };
            var rows = await ApplyTab(ApplyFilters(TicketsWithDetails(), filters), tab)
                .OrderByDescending(t => t.ReportedAt)
                .ToListAsync();

            static string Cell(string? value) => "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";

            var csv = new StringBuilder();
            csv.AppendLine("Nr zgłoszenia;Data zgłoszenia;Zakład;Hala;Maszyna;Kategoria;Priorytet;Status;Zgłaszający;Serwisant;Czas reakcji [min];Czas naprawy [min];Opis");
            foreach (var t in rows)
            {
                csv.AppendLine(string.Join(";",
                    Cell(t.Number),
                    Cell(t.ReportedAt.ToString("yyyy-MM-dd HH:mm")),
                    Cell(t.Machine.Hall.Plant.Name),
                    Cell(t.Machine.Hall.Name),
                    Cell(t.Machine.Label),
                    Cell(t.Category.Name),
                    Cell(t.Priority.GetDisplayName()),
                    Cell(t.Status.GetDisplayName()),
                    Cell(t.Reporter?.FullName),
                    Cell(t.Technician?.FullName),
                    Cell(t.ReactionTime.HasValue ? Math.Round(t.ReactionTime.Value.TotalMinutes).ToString() : ""),
                    Cell(t.RepairTime.HasValue ? Math.Round(t.RepairTime.Value.TotalMinutes).ToString() : ""),
                    Cell(t.Description)));
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
            return File(bytes, "text/csv", $"zgloszenia_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        }
        #endregion

        #region szczegóły i protokół
        // GET: Tickets/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var vm = await BuildDetailsAsync(id.Value);
            if (vm == null) return NotFound();
            if (!await CanViewAsync(vm.Ticket)) return Forbid();

            return View(vm);
        }

        // POST: Tickets/SaveProtocol – zapis wersji roboczej lub zakończenie naprawy
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveProtocol(RepairProtocolViewModel protocol)
        {
            var ticket = await _db.Tickets.Include(t => t.Machine).FirstOrDefaultAsync(t => t.TicketId == protocol.TicketId);
            if (ticket == null) return NotFound();
            if (!CanWork(ticket)) return Forbid();

            var completing = protocol.SubmitAction == "complete";
            if (completing)
            {
                if (string.IsNullOrWhiteSpace(protocol.RootCause))
                    ModelState.AddModelError("Protocol.RootCause", "Podaj rozpoznaną przyczynę awarii.");
                if (string.IsNullOrWhiteSpace(protocol.ActionsTaken))
                    ModelState.AddModelError("Protocol.ActionsTaken", "Opisz wykonane czynności naprawcze.");

                var start = protocol.RepairStartedAt ?? ticket.RepairStartedAt ?? ticket.AcceptedAt ?? ticket.ReportedAt;
                var end = protocol.RepairEndedAt ?? DateTime.Now;
                if (end < start)
                    ModelState.AddModelError("Protocol.RepairEndedAt", "Czas zakończenia nie może być wcześniejszy niż czas rozpoczęcia.");
                if (end > DateTime.Now.AddMinutes(5))
                    ModelState.AddModelError("Protocol.RepairEndedAt", "Czas zakończenia nie może być z przyszłości.");

                protocol.RepairStartedAt = start;
                protocol.RepairEndedAt = end;
            }

            if (!ModelState.IsValid)
            {
                var vm = await BuildDetailsAsync(ticket.TicketId);
                if (vm == null) return NotFound();
                vm.Protocol = protocol;
                this.Toast("danger", "Nie zapisano protokołu", "Uzupełnij wymagane pola zaznaczone na czerwono.");
                return View("Details", vm);
            }

            ticket.RootCause = protocol.RootCause?.Trim();
            ticket.ActionsTaken = protocol.ActionsTaken?.Trim();
            ticket.ReplacedParts = protocol.ReplacedParts?.Trim();
            ticket.PartsSource = protocol.PartsSource?.Trim();
            ticket.OperationalAfterRepair = protocol.OperationalAfterRepair;
            if (protocol.RepairStartedAt.HasValue) ticket.RepairStartedAt = protocol.RepairStartedAt;

            var userId = _userManager.GetUserId(User);
            if (completing)
            {
                ticket.RepairEndedAt = protocol.RepairEndedAt;
                ticket.Status = TicketStatus.Repaired;
                var minutes = (int)Math.Round((ticket.RepairEndedAt!.Value - ticket.RepairStartedAt!.Value).TotalMinutes);
                _tickets.AddEvent(ticket, TicketEventType.Repaired, "Zakończenie naprawy – oczekuje na odbiór", userId,
                    $"Czas naprawy: {minutes} min. {(ticket.OperationalAfterRepair ? "Urządzenie sprawne." : "Urządzenie wymaga dalszej obserwacji.")}");
                if (ticket.OperationalAfterRepair)
                {
                    await _tickets.RefreshMachineStateAsync(ticket.Machine, ticket.TicketId);
                }
                await _db.SaveChangesAsync();
                this.Toast("success", "Naprawa zakończona sukcesem!",
                    $"Zgłoszenie #{ticket.Number}: {ticket.Machine.Label}. MTTR: {minutes} min.");
            }
            else
            {
                await _db.SaveChangesAsync();
                this.Toast("info", "Zapisano wersję roboczą", $"Protokół zgłoszenia #{ticket.Number} został zapisany.");
            }

            return RedirectToAction(nameof(Details), new { id = ticket.TicketId });
        }
        #endregion

        #region obieg zgłoszenia
        // POST: Tickets/Accept/5 – serwisant przyjmuje zgłoszenie
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.Technician)]
        public async Task<IActionResult> Accept(int id, string? note, string? returnUrl)
        {
            var ticket = await _db.Tickets.Include(t => t.Machine).ThenInclude(m => m.Hall)
                .FirstOrDefaultAsync(t => t.TicketId == id);
            if (ticket == null) return NotFound();

            var userId = _userManager.GetUserId(User)!;
            if (ticket.Status != TicketStatus.New && ticket.Status != TicketStatus.AwaitingAcceptance)
            {
                this.Toast("warning", "Zgłoszenie już przyjęte", $"Zgłoszenie #{ticket.Number} jest obecnie: {ticket.Status.GetDisplayName()}.");
                return RedirectToAction(nameof(Details), new { id });
            }
            if (ticket.TechnicianId != null && ticket.TechnicianId != userId)
            {
                this.Toast("warning", "Zgłoszenie przydzielone innemu serwisantowi", "Skontaktuj się z kierownikiem UR.");
                return RedirectToAction(nameof(Details), new { id });
            }

            ticket.TechnicianId = userId;
            ticket.Status = TicketStatus.Accepted;
            ticket.AcceptedAt = DateTime.Now;
            _tickets.AddEvent(ticket, TicketEventType.Accepted, "Przyjęcie zlecenia przez serwisanta", userId, note);
            await _db.SaveChangesAsync();

            var user = await _userManager.GetUserAsync(User);
            this.Toast("info", "Zgłoszenie przyjęte przez serwisanta",
                $"{user?.FullName} zaakceptował zgłoszenie #{ticket.Number} – {ticket.Machine.Hall.Name}.");
            return this.RedirectLocal(returnUrl, nameof(Details), new { id });
        }

        // POST: Tickets/ChangeStatus – diagnoza, naprawa, oczekiwanie na części, wznowienie
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeStatus(int id, string step, string? note, string? returnUrl)
        {
            var ticket = await _db.Tickets.Include(t => t.Machine).FirstOrDefaultAsync(t => t.TicketId == id);
            if (ticket == null) return NotFound();
            if (!CanWork(ticket)) return Forbid();

            var userId = _userManager.GetUserId(User);
            switch (step)
            {
                case "diagnosis" when ticket.Status == TicketStatus.Accepted:
                    ticket.Status = TicketStatus.Diagnosis;
                    _tickets.AddEvent(ticket, TicketEventType.Diagnosis, "Rozpoczęcie diagnozy na maszynie", userId, note);
                    this.Toast("info", "Diagnoza rozpoczęta", $"Zgłoszenie #{ticket.Number}: {ticket.Machine.Label}.");
                    break;

                case "repair" when ticket.Status == TicketStatus.Accepted || ticket.Status == TicketStatus.Diagnosis:
                    ticket.Status = TicketStatus.InRepair;
                    ticket.RepairStartedAt ??= DateTime.Now;
                    _tickets.AddEvent(ticket, TicketEventType.RepairStarted, "Rozpoczęcie naprawy", userId, note);
                    this.Toast("info", "Naprawa w toku", $"Zgłoszenie #{ticket.Number}: {ticket.Machine.Label}.");
                    break;

                case "parts" when ticket.Status == TicketStatus.Diagnosis || ticket.Status == TicketStatus.InRepair:
                    ticket.Status = TicketStatus.AwaitingParts;
                    _tickets.AddEvent(ticket, TicketEventType.AwaitingParts, "Wstrzymano: oczekuje na części", userId, note);
                    this.Toast("warning", "Wstrzymano: oczekuje na części",
                        $"{ticket.Machine.Label}: {(string.IsNullOrWhiteSpace(note) ? "naprawa wstrzymana do czasu dostawy." : note)}");
                    break;

                case "resume" when ticket.Status == TicketStatus.AwaitingParts:
                    ticket.Status = TicketStatus.InRepair;
                    ticket.RepairStartedAt ??= DateTime.Now;
                    _tickets.AddEvent(ticket, TicketEventType.Resumed, "Wznowiono naprawę po dostawie części", userId, note);
                    this.Toast("info", "Naprawa wznowiona", $"Zgłoszenie #{ticket.Number}: {ticket.Machine.Label}.");
                    break;

                default:
                    this.Toast("warning", "Operacja niedostępna",
                        $"Nie można wykonać tej operacji dla statusu „{ticket.Status.GetDisplayName()}”.");
                    return RedirectToAction(nameof(Details), new { id });
            }

            await _db.SaveChangesAsync();
            return this.RedirectLocal(returnUrl, nameof(Details), new { id });
        }

        // POST: Tickets/Assign – administrator przydziela serwisanta
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Assign(int id, string? technicianId)
        {
            var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.TicketId == id);
            if (ticket == null) return NotFound();
            if (!ticket.IsOpen)
            {
                this.Toast("warning", "Nie można zmienić serwisanta", "Zgłoszenie jest już naprawione lub zamknięte.");
                return RedirectToAction(nameof(Details), new { id });
            }

            var technician = string.IsNullOrEmpty(technicianId) ? null : await _userManager.FindByIdAsync(technicianId);
            if (technician == null || !await _userManager.IsInRoleAsync(technician, Roles.Technician))
            {
                this.Toast("danger", "Nie wybrano serwisanta", "Wskaż serwisanta z listy.");
                return RedirectToAction(nameof(Details), new { id });
            }

            ticket.TechnicianId = technician.Id;
            if (ticket.Status == TicketStatus.New)
            {
                ticket.Status = TicketStatus.AwaitingAcceptance;
            }
            _tickets.AddEvent(ticket, TicketEventType.Assigned, $"Przydzielono serwisanta: {technician.FullName}", _userManager.GetUserId(User));
            await _db.SaveChangesAsync();

            this.Toast("success", "Przydzielono serwisanta", $"{technician.FullName} otrzymał zgłoszenie #{ticket.Number}.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Tickets/Reject – administrator odrzuca zgłoszenie
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = Roles.Admin)]
        public async Task<IActionResult> Reject(int id, string? reason)
        {
            var ticket = await _db.Tickets.Include(t => t.Machine).FirstOrDefaultAsync(t => t.TicketId == id);
            if (ticket == null) return NotFound();
            if (ticket.Status != TicketStatus.New && ticket.Status != TicketStatus.AwaitingAcceptance)
            {
                this.Toast("warning", "Nie można odrzucić", "Odrzucić można tylko zgłoszenie, które nie zostało przyjęte.");
                return RedirectToAction(nameof(Details), new { id });
            }
            if (string.IsNullOrWhiteSpace(reason))
            {
                this.Toast("danger", "Podaj powód odrzucenia", "Powód zostanie zapisany w historii zgłoszenia.");
                return RedirectToAction(nameof(Details), new { id });
            }

            ticket.Status = TicketStatus.Rejected;
            ticket.ClosedAt = DateTime.Now;
            _tickets.AddEvent(ticket, TicketEventType.Rejected, "Zgłoszenie odrzucone", _userManager.GetUserId(User), reason);
            await _tickets.RefreshMachineStateAsync(ticket.Machine, ticket.TicketId);
            await _db.SaveChangesAsync();

            this.Toast("warning", "Zgłoszenie odrzucone", $"#{ticket.Number}: {reason}");
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Tickets/Close – odbiór naprawy i ostateczne zamknięcie
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Close(int id, Rating? rating, string? comment)
        {
            var ticket = await _db.Tickets.Include(t => t.Machine).FirstOrDefaultAsync(t => t.TicketId == id);
            if (ticket == null) return NotFound();
            if (!CanClose(ticket)) return Forbid();

            if (rating == null || (int)rating < 1 || (int)rating > 5)
            {
                this.Toast("danger", "Wybierz ocenę naprawy", "Oceń jakość naprawy w skali od 1 do 5 gwiazdek.");
                return RedirectToAction(nameof(Details), new { id });
            }

            ticket.Status = TicketStatus.Closed;
            ticket.ClosedAt = DateTime.Now;
            ticket.ClosureRating = rating;
            ticket.ClosureComment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim();
            _tickets.AddEvent(ticket, TicketEventType.Closed, "Weryfikacja i ostateczne zamknięcie", _userManager.GetUserId(User),
                $"Ocena naprawy: {(int)rating}/5" + (ticket.ClosureComment != null ? $" • {ticket.ClosureComment}" : ""));
            await _db.SaveChangesAsync();

            this.Toast("success", "Zgłoszenie zamknięte", $"#{ticket.Number}: {ticket.Machine.Label} – naprawa odebrana.");
            return RedirectToAction(nameof(Details), new { id });
        }

        // POST: Tickets/UploadPhoto – dokumentacja fotograficzna
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadPhoto(int id, PhotoKind kind, string? caption, IFormFile? file)
        {
            var ticket = await _db.Tickets.Include(t => t.Photos).FirstOrDefaultAsync(t => t.TicketId == id);
            if (ticket == null) return NotFound();
            if (!await CanViewAsync(ticket) || ticket.Status == TicketStatus.Closed || ticket.Status == TicketStatus.Rejected)
            {
                return Forbid();
            }

            if (file == null || !TicketService.IsAllowedImage(file))
            {
                this.Toast("danger", "Nie dodano zdjęcia", "Wybierz plik JPG, PNG, GIF lub WEBP (maks. 10 MB).");
                return RedirectToAction(nameof(Details), new { id });
            }

            var fileName = await _tickets.SavePhotoAsync(file);
            var user = await _userManager.GetUserAsync(User);
            ticket.Photos.Add(new TicketPhoto
            {
                FileName = fileName!,
                Kind = kind,
                Caption = string.IsNullOrWhiteSpace(caption) ? null : caption.Trim(),
                AddedBy = user?.FullName
            });
            _tickets.AddEvent(ticket, TicketEventType.Photo, $"Dodano zdjęcie: {kind.GetDisplayName()}", user?.Id, caption);
            await _db.SaveChangesAsync();

            this.Toast("success", "Dodano zdjęcie", $"Zdjęcie dołączono do zgłoszenia #{ticket.Number}.");
            return RedirectToAction(nameof(Details), new { id });
        }
        #endregion

        #region nowe zgłoszenie
        // GET: Tickets/Create
        public async Task<IActionResult> Create(int? machineId)
        {
            var user = await _userManager.GetUserAsync(User);
            var vm = new TicketCreateViewModel { MachineId = machineId ?? user?.MachineId };
            await FillCreateListsAsync(vm);
            return View(vm);
        }

        // POST: Tickets/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TicketCreateViewModel model)
        {
            var photos = model.Photos?.Where(p => p.Length > 0).ToList() ?? new List<IFormFile>();
            if (photos.Count > MaxPhotosPerTicket)
                ModelState.AddModelError(nameof(model.Photos), $"Możesz dołączyć maksymalnie {MaxPhotosPerTicket} zdjęć.");
            if (photos.Any(p => !TicketService.IsAllowedImage(p)))
                ModelState.AddModelError(nameof(model.Photos), "Dozwolone są zdjęcia JPG, PNG, GIF lub WEBP do 10 MB.");

            var machine = model.MachineId.HasValue
                ? await _db.Machines.Include(m => m.Hall).FirstOrDefaultAsync(m => m.MachineId == model.MachineId)
                : null;
            if (model.MachineId.HasValue && machine == null)
                ModelState.AddModelError(nameof(model.MachineId), "Wybrana maszyna nie istnieje.");

            var category = model.CategoryId.HasValue
                ? await _db.FailureCategories.FirstOrDefaultAsync(c => c.CategoryId == model.CategoryId && c.Active)
                : null;
            if (model.CategoryId.HasValue && category == null)
                ModelState.AddModelError(nameof(model.CategoryId), "Wybrana kategoria jest niedostępna.");

            if (!ModelState.IsValid || machine == null || category == null)
            {
                await FillCreateListsAsync(model);
                return View(model);
            }

            var userId = _userManager.GetUserId(User);
            var ticket = new Ticket
            {
                Number = await _tickets.GenerateNumberAsync(),
                MachineId = machine.MachineId,
                CategoryId = category.CategoryId,
                Priority = model.Priority ?? TicketPriority.Normal,
                Description = model.Description.Trim(),
                Status = TicketStatus.New,
                ReportedAt = DateTime.Now,
                ReporterId = userId
            };
            _tickets.AddEvent(ticket, TicketEventType.Created, "Zgłoszenie zarejestrowane", userId);
            _tickets.AddEvent(ticket, TicketEventType.Notification, "Powiadomiono dyżurnych serwisantów (panel serwisu)", null);

            var user = await _userManager.GetUserAsync(User);
            foreach (var photo in photos)
            {
                var fileName = await _tickets.SavePhotoAsync(photo);
                if (fileName != null)
                {
                    ticket.Photos.Add(new TicketPhoto
                    {
                        FileName = fileName,
                        Kind = PhotoKind.BeforeRepair,
                        Caption = Path.GetFileNameWithoutExtension(photo.FileName),
                        AddedBy = user?.FullName
                    });
                }
            }

            // Awaria krytyczna zatrzymuje maszynę
            if (ticket.Priority == TicketPriority.Critical)
            {
                machine.State = MachineState.Breakdown;
            }

            _db.Tickets.Add(ticket);
            await _db.SaveChangesAsync();

            if (ticket.Priority == TicketPriority.Critical)
                this.Toast("danger", "Nowe zgłoszenie awarii krytycznej!",
                    $"{machine.Label} zatrzymała linię {machine.Line ?? machine.Hall.Name}. Zgłoszenie #{ticket.Number} trafiło do dyżurnych serwisantów.");
            else
                this.Toast("success", "Zgłoszenie wysłane do serwisu",
                    $"#{ticket.Number}: {machine.Label}. Dyżurni serwisanci zobaczą je w swoim panelu.");

            if (User.IsInRole(Roles.Operator)) return RedirectToAction("Index", "Operator");
            return RedirectToAction(nameof(Details), new { id = ticket.TicketId });
        }
        #endregion

        #region metody pomocnicze
        private IQueryable<Ticket> TicketsWithDetails() => _db.Tickets
            .Include(t => t.Machine).ThenInclude(m => m.Hall).ThenInclude(h => h.Plant)
            .Include(t => t.Category)
            .Include(t => t.Reporter)
            .Include(t => t.Technician);

        private static IQueryable<Ticket> ApplyFilters(IQueryable<Ticket> query, TicketListViewModel f)
        {
            if (!string.IsNullOrWhiteSpace(f.Q))
            {
                var s = f.Q.Trim().TrimStart('#');
                query = query.Where(t =>
                    t.Number.Contains(s) ||
                    t.Machine.Code.Contains(s) ||
                    t.Machine.Name.Contains(s) ||
                    t.Machine.Hall.Name.Contains(s) ||
                    t.Description.Contains(s) ||
                    (t.Reporter != null && ((t.Reporter.FirstName ?? "") + " " + (t.Reporter.LastName ?? "")).Contains(s)));
            }
            if (f.PlantId.HasValue) query = query.Where(t => t.Machine.Hall.PlantId == f.PlantId);
            if (f.HallId.HasValue) query = query.Where(t => t.Machine.HallId == f.HallId);
            if (f.CategoryId.HasValue) query = query.Where(t => t.CategoryId == f.CategoryId);
            if (f.Priority.HasValue) query = query.Where(t => t.Priority == f.Priority);
            if (!string.IsNullOrEmpty(f.TechnicianId))
            {
                query = f.TechnicianId == "none"
                    ? query.Where(t => t.TechnicianId == null)
                    : query.Where(t => t.TechnicianId == f.TechnicianId);
            }
            return query;
        }

        private static IQueryable<Ticket> ApplyTab(IQueryable<Ticket> query, string? tab) => tab switch
        {
            "new" => query.Where(t => t.Status == TicketStatus.New || t.Status == TicketStatus.AwaitingAcceptance),
            "critical" => query.Where(t => t.Priority == TicketPriority.Critical && t.Status <= TicketStatus.AwaitingParts),
            "repair" => query.Where(t => t.Status == TicketStatus.Accepted || t.Status == TicketStatus.Diagnosis || t.Status == TicketStatus.InRepair),
            "parts" => query.Where(t => t.Status == TicketStatus.AwaitingParts),
            "repaired" => query.Where(t => t.Status == TicketStatus.Repaired),
            "closed" => query.Where(t => t.Status == TicketStatus.Closed || t.Status == TicketStatus.Rejected),
            _ => query
        };

        private async Task FillFilterListsAsync(TicketListViewModel vm)
        {
            vm.Plants = await _db.Plants.OrderBy(p => p.Name)
                .Select(p => new SelectListItem { Value = p.PlantId.ToString(), Text = p.Name, Selected = p.PlantId == vm.PlantId })
                .ToListAsync();
            var halls = await _db.Halls.Include(h => h.Plant)
                .Where(h => !vm.PlantId.HasValue || h.PlantId == vm.PlantId)
                .ToListAsync();
            vm.Halls = SelectLists.Halls(halls, vm.HallId);
            vm.Categories = await _db.FailureCategories.Where(c => c.Display).OrderBy(c => c.Name)
                .Select(c => new SelectListItem { Value = c.CategoryId.ToString(), Text = c.Name, Selected = c.CategoryId == vm.CategoryId })
                .ToListAsync();
            var technicians = await _userManager.GetUsersInRoleAsync(Roles.Technician);
            vm.Technicians = SelectLists.Users(technicians, vm.TechnicianId);
            vm.Technicians.Insert(0, new SelectListItem { Value = "none", Text = "Nieprzypisane", Selected = vm.TechnicianId == "none" });
        }

        private async Task FillCreateListsAsync(TicketCreateViewModel vm)
        {
            var machines = await _db.Machines
                .Include(m => m.Hall).ThenInclude(h => h.Plant)
                .Where(m => m.State != MachineState.Disabled)
                .ToListAsync();
            vm.Machines = SelectLists.Machines(machines, vm.MachineId);
            vm.SelectedMachine = machines.FirstOrDefault(m => m.MachineId == vm.MachineId);
            vm.Categories = await _db.FailureCategories
                .Where(c => c.Active && c.Display)
                .OrderBy(c => c.CategoryId)
                .ToListAsync();
        }

        private async Task<TicketDetailsViewModel?> BuildDetailsAsync(int id)
        {
            var ticket = await _db.Tickets
                .Include(t => t.Machine).ThenInclude(m => m.Hall).ThenInclude(h => h.Plant)
                .Include(t => t.Category)
                .Include(t => t.Reporter)
                .Include(t => t.Technician)
                .Include(t => t.Photos)
                .Include(t => t.Events).ThenInclude(e => e.User)
                .FirstOrDefaultAsync(t => t.TicketId == id);
            if (ticket == null) return null;

            var userId = _userManager.GetUserId(User);
            var isAdmin = User.IsInRole(Roles.Admin);
            var isTechnician = User.IsInRole(Roles.Technician);

            var vm = new TicketDetailsViewModel
            {
                Ticket = ticket,
                CanAccept = isTechnician &&
                            (ticket.Status == TicketStatus.New || ticket.Status == TicketStatus.AwaitingAcceptance) &&
                            (ticket.TechnicianId == null || ticket.TechnicianId == userId),
                CanWork = CanWork(ticket),
                CanClose = CanClose(ticket),
                CanAssign = isAdmin && ticket.IsOpen,
                CanReject = isAdmin && (ticket.Status == TicketStatus.New || ticket.Status == TicketStatus.AwaitingAcceptance),
                CanUpload = ticket.Status != TicketStatus.Closed && ticket.Status != TicketStatus.Rejected,
                Protocol = new RepairProtocolViewModel
                {
                    TicketId = ticket.TicketId,
                    RootCause = ticket.RootCause,
                    ActionsTaken = ticket.ActionsTaken,
                    ReplacedParts = ticket.ReplacedParts,
                    PartsSource = ticket.PartsSource,
                    RepairStartedAt = ticket.RepairStartedAt ?? ticket.AcceptedAt,
                    RepairEndedAt = ticket.RepairEndedAt ?? RoundToMinute(DateTime.Now),
                    OperationalAfterRepair = ticket.Status == TicketStatus.Repaired || ticket.Status == TicketStatus.Closed
                        ? ticket.OperationalAfterRepair
                        : true
                }
            };

            if (vm.CanAssign)
            {
                var technicians = await _userManager.GetUsersInRoleAsync(Roles.Technician);
                vm.Technicians = SelectLists.Users(technicians, ticket.TechnicianId);
            }
            return vm;
        }

        private static DateTime RoundToMinute(DateTime value) =>
            new DateTime(value.Year, value.Month, value.Day, value.Hour, value.Minute, 0);

        // Prace naprawcze: przypisany serwisant lub administrator, zgłoszenie w toku
        private bool CanWork(Ticket ticket)
        {
            var inProgress = ticket.Status == TicketStatus.Accepted || ticket.Status == TicketStatus.Diagnosis ||
                             ticket.Status == TicketStatus.InRepair || ticket.Status == TicketStatus.AwaitingParts;
            if (!inProgress) return false;
            if (User.IsInRole(Roles.Admin)) return true;
            return User.IsInRole(Roles.Technician) && ticket.TechnicianId == _userManager.GetUserId(User);
        }

        // Odbiór naprawy: administrator lub operator, który zgłosił awarię
        private bool CanClose(Ticket ticket) =>
            ticket.Status == TicketStatus.Repaired &&
            (User.IsInRole(Roles.Admin) || ticket.ReporterId == _userManager.GetUserId(User));

        // Operator widzi swoje zgłoszenia i zgłoszenia swojego stanowiska
        private async Task<bool> CanViewAsync(Ticket ticket)
        {
            if (User.IsInRole(Roles.Admin) || User.IsInRole(Roles.Technician)) return true;
            var user = await _userManager.GetUserAsync(User);
            return user != null && (ticket.ReporterId == user.Id || (user.MachineId.HasValue && ticket.MachineId == user.MachineId));
        }
        #endregion
    }
}
