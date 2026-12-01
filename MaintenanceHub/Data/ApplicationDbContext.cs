using MaintenanceHub.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceHub.Data
{
    public class ApplicationDbContext : IdentityDbContext<AppUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Plant> Plants => Set<Plant>();
        public DbSet<Hall> Halls => Set<Hall>();
        public DbSet<Machine> Machines => Set<Machine>();
        public DbSet<FailureCategory> FailureCategories => Set<FailureCategory>();
        public DbSet<Ticket> Tickets => Set<Ticket>();
        public DbSet<TicketEvent> TicketEvents => Set<TicketEvent>();
        public DbSet<TicketPhoto> TicketPhotos => Set<TicketPhoto>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Hall -> Plant
            // Każda hala należy do zakładu.
            // Nie można usunąć zakładu, w którym są hale.
            modelBuilder.Entity<Hall>()
                .HasOne(h => h.Plant)
                .WithMany(p => p.Halls)
                .HasForeignKey(h => h.PlantId)
                .OnDelete(DeleteBehavior.Restrict);

            // Machine -> Hall
            // Każda maszyna stoi w hali.
            // Nie można usunąć hali, w której są maszyny.
            modelBuilder.Entity<Machine>()
                .HasOne(m => m.Hall)
                .WithMany(h => h.Machines)
                .HasForeignKey(m => m.HallId)
                .OnDelete(DeleteBehavior.Restrict);

            // Kod maszyny jest unikalny (np. PK-01)
            modelBuilder.Entity<Machine>()
                .HasIndex(m => m.Code)
                .IsUnique();

            // AppUser -> Plant
            // Zakład pracownika jest opcjonalny.
            // Usunięcie zakładu zeruje przypisanie pracownika.
            modelBuilder.Entity<AppUser>()
                .HasOne(u => u.Plant)
                .WithMany(p => p.Users)
                .HasForeignKey(u => u.PlantId)
                .OnDelete(DeleteBehavior.SetNull);

            // AppUser -> Machine (stanowisko operatora)
            // Usunięcie maszyny zeruje stanowisko operatora.
            modelBuilder.Entity<AppUser>()
                .HasOne(u => u.Workstation)
                .WithMany(m => m.Operators)
                .HasForeignKey(u => u.MachineId)
                .OnDelete(DeleteBehavior.SetNull);

            // Ticket -> Machine
            // Każde zgłoszenie dotyczy maszyny.
            // Nie można usunąć maszyny, która ma historię zgłoszeń.
            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Machine)
                .WithMany(m => m.Tickets)
                .HasForeignKey(t => t.MachineId)
                .OnDelete(DeleteBehavior.Restrict);

            // Ticket -> FailureCategory
            // Nie można usunąć kategorii, do której przypisane są zgłoszenia.
            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Category)
                .WithMany(c => c.Tickets)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Ticket -> AppUser (zgłaszający)
            // Zgłaszający jest opcjonalny.
            // Usunięcie użytkownika nie powoduje usunięcia jego zgłoszeń.
            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Reporter)
                .WithMany(u => u.ReportedTickets)
                .HasForeignKey(t => t.ReporterId)
                .OnDelete(DeleteBehavior.SetNull);

            // Ticket -> AppUser (serwisant)
            // SQL Server nie pozwala na dwie kaskadowe ścieżki z AspNetUsers do Tickets,
            // dlatego zerowanie klucza wykonuje EF Core po stronie aplikacji (ClientSetNull).
            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.Technician)
                .WithMany(u => u.AssignedTickets)
                .HasForeignKey(t => t.TechnicianId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            // Numer zgłoszenia jest unikalny (np. ZG-2026-0842)
            modelBuilder.Entity<Ticket>()
                .HasIndex(t => t.Number)
                .IsUnique();

            // TicketEvent -> Ticket
            // Usunięcie zgłoszenia powoduje usunięcie jego historii.
            modelBuilder.Entity<TicketEvent>()
                .HasOne(e => e.Ticket)
                .WithMany(t => t.Events)
                .HasForeignKey(e => e.TicketId)
                .OnDelete(DeleteBehavior.Cascade);

            // TicketEvent -> AppUser
            // Usunięcie użytkownika zeruje autora wpisu (po stronie aplikacji).
            modelBuilder.Entity<TicketEvent>()
                .HasOne(e => e.User)
                .WithMany(u => u.TicketEvents)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            // TicketPhoto -> Ticket
            // Usunięcie zgłoszenia powoduje usunięcie wpisów o zdjęciach.
            modelBuilder.Entity<TicketPhoto>()
                .HasOne(p => p.Ticket)
                .WithMany(t => t.Photos)
                .HasForeignKey(p => p.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
