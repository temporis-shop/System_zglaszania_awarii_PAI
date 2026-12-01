using MaintenanceHub.Data;
using MaintenanceHub.Models;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceHub.Services
{
    // Logika obiegu zgłoszeń: numeracja, wpisy w historii, zdjęcia, stan maszyny
    public class TicketService
    {
        private static readonly string[] AllowedImageExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
        private const long MaxImageBytes = 10 * 1024 * 1024; // 10 MB

        private readonly ApplicationDbContext _db;
        private readonly IWebHostEnvironment _env;

        public TicketService(ApplicationDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // Kolejny numer w formacie ZG-RRRR-NNNN
        public async Task<string> GenerateNumberAsync()
        {
            var prefix = $"ZG-{DateTime.Now.Year}-";
            var last = await _db.Tickets
                .Where(t => t.Number.StartsWith(prefix))
                .OrderByDescending(t => t.Number)
                .Select(t => t.Number)
                .FirstOrDefaultAsync();

            var next = 1;
            if (last != null && int.TryParse(last.Substring(prefix.Length), out var current))
            {
                next = current + 1;
            }
            return prefix + next.ToString("0000");
        }

        // Dodaje wpis do historii zgłoszenia (Audit Trail)
        public void AddEvent(Ticket ticket, TicketEventType type, string title, string? userId, string? note = null)
        {
            ticket.Events.Add(new TicketEvent
            {
                Type = type,
                Title = title,
                UserId = userId,
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
                CreatedAt = DateTime.Now
            });
        }

        public static bool IsAllowedImage(IFormFile file)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            return file.Length > 0 && file.Length <= MaxImageBytes && AllowedImageExtensions.Contains(extension);
        }

        // Zapis zdjęcia w wwwroot/img i zwrot nazwy pliku
        public async Task<string?> SavePhotoAsync(IFormFile file)
        {
            if (!IsAllowedImage(file)) return null;

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var fileName = $"{DateTime.Now:yyyyMMddHHmmss}_{Guid.NewGuid():N}{extension}";
            var folder = Path.Combine(_env.WebRootPath, "img");
            Directory.CreateDirectory(folder);

            await using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
            await file.CopyToAsync(stream);
            return fileName;
        }

        // Zapis dokumentacji PDF maszyny w wwwroot/docs
        public async Task<string?> SaveDocumentAsync(IFormFile file, string machineCode)
        {
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (file.Length == 0 || file.Length > 25 * 1024 * 1024 || extension != ".pdf") return null;

            var safeCode = new string(machineCode.Where(char.IsLetterOrDigit).ToArray());
            var fileName = $"DTR_{safeCode}_{DateTime.Now:yyyyMMddHHmmss}.pdf";
            var folder = Path.Combine(_env.WebRootPath, "docs");
            Directory.CreateDirectory(folder);

            await using var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create);
            await file.CopyToAsync(stream);
            return fileName;
        }

        // Po naprawie: maszyna wraca do pracy, jeśli nie ma innych otwartych awarii krytycznych
        public async Task RefreshMachineStateAsync(Machine machine, int? ignoreTicketId = null)
        {
            var otherCritical = await _db.Tickets.AnyAsync(t =>
                t.MachineId == machine.MachineId &&
                t.TicketId != ignoreTicketId &&
                t.Priority == TicketPriority.Critical &&
                t.Status <= TicketStatus.AwaitingParts);

            if (!otherCritical && machine.State == MachineState.Breakdown)
            {
                machine.State = MachineState.Online;
            }
        }
    }
}
