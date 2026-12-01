using MaintenanceHub.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceHub.Data
{
    // Tworzy bazę (jeśli nie istnieje), role oraz dane demonstracyjne zgodne z projektem Figma
    public static class DbSeeder
    {
        public const string DemoPassword = "Haslo123!";

        private record FailureTemplate(string Description, string Cause, string Actions, string? Parts);

        public static async Task InitializeAsync(IServiceProvider services)
        {
            var db = services.GetRequiredService<ApplicationDbContext>();
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

            // Jeżeli w projekcie są migracje (Add-Migration) – aktualizujemy bazę (Update-Database),
            // w przeciwnym razie tworzymy schemat bezpośrednio na podstawie modelu.
            if (db.Database.GetMigrations().Any())
            {
                await db.Database.MigrateAsync();
            }
            else
            {
                await db.Database.EnsureCreatedAsync();
            }

            // Role systemowe (tabela AspNetRoles)
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var role in Roles.All)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            // Dane demonstracyjne wprowadzamy tylko do pustej bazy
            if (await db.Plants.AnyAsync())
            {
                return;
            }

            logger.LogInformation("Wypełnianie bazy danymi demonstracyjnymi Maintenance Hub...");
            var userManager = services.GetRequiredService<UserManager<AppUser>>();
            var random = new Random(2026);
            var now = DateTime.Now;
            var today = DateTime.Today;

            #region zakłady, hale, maszyny, kategorie
            var north = new Plant
            {
                Name = "Zakład Północ",
                Code = "PN",
                Address = "ul. Przemysłowa 12, 09-400 Płock",
                Description = "Linie pakowania L-1 i L-2, montaż zrobotyzowany, magazyn techniczny."
            };
            var south = new Plant
            {
                Name = "Zakład Południe",
                Code = "PD",
                Address = "ul. Fabryczna 5, 09-411 Płock",
                Description = "Pakowanie zbiorcze, kartoniarki oraz stanowiska spawalnicze."
            };

            var hallA = new Hall { Name = "Hala A", Plant = north, Description = "Hala produkcyjna – linia pakowania L-1." };
            var hallAssembly = new Hall { Name = "Hala Montażu", Plant = north, Description = "Montaż zrobotyzowany, linia L-3." };
            var techStore = new Hall { Name = "Magazyn Tech.", Plant = north, Description = "Magazyn techniczny i paletyzacja." };
            var hallB = new Hall { Name = "Hala B", Plant = north, Description = "Prasy i sprężarkownia." };
            var packing = new Hall { Name = "Hala Pakowania", Plant = south, Description = "Pakowanie zbiorcze, linie L-4 i L-5." };
            var southAssembly = new Hall { Name = "Montaż", Plant = south, Description = "Stanowiska spawalnicze, linia L-6." };

            Machine NewMachine(string code, string name, string description, string manufacturer, string model,
                string? line, Hall hall, string? documentation = null, MachineState state = MachineState.Online) => new Machine
                {
                    Code = code,
                    Name = name,
                    Description = description,
                    Manufacturer = manufacturer,
                    Model = model,
                    SerialNumber = $"2024-NX-{random.Next(1000, 9999)}",
                    Line = line,
                    Hall = hall,
                    DocumentationFile = documentation,
                    State = state
                };

            var pk01 = NewMachine("PK-01", "Pakowaczka", "Pakowaczka automatyczna z modułem zgrzewania folii", "ULMA Packaging", "FR-400", "L-1", hallA, "Schemat_pneumatyczny_PK01_Festo.pdf", MachineState.Breakdown);
            var r02 = NewMachine("R-02", "Robot FANUC", "Robot przemysłowy – podawanie detali na linii montażu", "FANUC", "M-20iD/25", "L-3", hallAssembly, "Instrukcja_FANUC_R02.pdf");
            var pt03 = NewMachine("PT-03", "Przenośnik", "Przenośnik taśmowy sekcji B", "Interroll", "BC-4000", "L-4", packing);
            var zg05 = NewMachine("ZG-05", "Zgrzewarka", "Zgrzewarka szczękowa do folii PE", "Hawo", "HPL 630", "L-1", hallA, "DTR_Zgrzewarka_ZG05.pdf");
            var k04 = NewMachine("K-04", "Kartoniarka", "Kartoniarka automatyczna – opakowania zbiorcze", "Schubert", "TLM-C", "L-5", packing);
            var pl06 = NewMachine("PL-06", "Paletyzator", "Paletyzator kolumnowy", "Fuji Yusoki", "EC-201", null, techStore);
            var kr16 = NewMachine("KR-16", "Robot KUKA", "Robot spawalniczy", "KUKA", "KR 16 R2010", "L-6", southAssembly);
            var pt01 = NewMachine("PT-01", "Przenośnik", "Przenośnik rolkowy linii montażu", "Interroll", "RM-8000", "L-3", hallAssembly);
            var zg02 = NewMachine("ZG-02", "Zgrzewarka", "Zgrzewarka impulsowa", "Hawo", "HPL 500", "L-5", packing);
            var ph07 = NewMachine("PH-07", "Prasa hydrauliczna", "Prasa hydrauliczna 100 t", "Ponar", "PHM-100", "L-2", hallB, null, MachineState.Breakdown);
            var sp08 = NewMachine("SP-08", "Sprężarka", "Sprężarka śrubowa sprężonego powietrza", "Atlas Copco", "GA 30", null, hallB, null, MachineState.Maintenance);
            var machines = new List<Machine> { pk01, r02, pt03, zg05, k04, pl06, kr16, pt01, zg02, ph07, sp08 };

            var mechanics = new FailureCategory { Name = "Mechanika", Description = "Uszkodzenia mechaniczne: łożyska, przekładnie, napędy, prowadnice.", Icon = "bi-gear", Color = "#2563EB" };
            var pneumatics = new FailureCategory { Name = "Pneumatyka", Description = "Wycieki i spadki ciśnienia, siłowniki, zawory, przewody pneumatyczne.", Icon = "bi-wind", Color = "#EA580C" };
            var automation = new FailureCategory { Name = "Automatyka", Description = "Sterowniki PLC, roboty, czujniki, błędy pozycjonowania i komunikacji.", Icon = "bi-robot", Color = "#7C3AED" };
            var electrics = new FailureCategory { Name = "Elektryka", Description = "Zasilanie, silniki, falowniki, grzałki i instalacja elektryczna.", Icon = "bi-lightning-charge", Color = "#CA8A04" };
            var other = new FailureCategory { Name = "Inna awaria", Description = "Usterki nieprzypisane do pozostałych kategorii.", Icon = "bi-question-circle", Color = "#64748B" };

            db.Plants.AddRange(north, south);
            db.Halls.AddRange(hallA, hallAssembly, techStore, hallB, packing, southAssembly);
            db.Machines.AddRange(machines);
            db.FailureCategories.AddRange(mechanics, pneumatics, automation, electrics, other);
            await db.SaveChangesAsync();
            #endregion

            #region użytkownicy
            async Task<AppUser> CreateUserAsync(string email, string firstName, string lastName, string role,
                string jobTitle, Plant? plant, Machine? workstation, string photo, bool onDuty = false)
            {
                var user = new AppUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true,
                    FirstName = firstName,
                    LastName = lastName,
                    JobTitle = jobTitle,
                    PlantId = plant?.PlantId,
                    MachineId = workstation?.MachineId,
                    Photo = photo,
                    IsOnDuty = onDuty
                };
                var result = await userManager.CreateAsync(user, DemoPassword);
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
                }
                await userManager.AddToRoleAsync(user, role);
                return user;
            }

            var admin = await CreateUserAsync("admin@mhub.pl", "Adam", "Dąbrowski", Roles.Admin, "Główny Inżynier / Admin", north, null, "man.png");

            var piotr = await CreateUserAsync("technik@mhub.pl", "Piotr", "Kowalski", Roles.Technician, "Technik UR", north, null, "man.png", onDuty: true);
            var tomasz = await CreateUserAsync("tomasz.lewandowski@mhub.pl", "Tomasz", "Lewandowski", Roles.Technician, "Technik UR", south, null, "man.png", onDuty: true);
            var michal = await CreateUserAsync("michal.kaczmarek@mhub.pl", "Michał", "Kaczmarek", Roles.Technician, "Technik UR – elektryk", north, null, "man.png");
            var szymanski = await CreateUserAsync("marek.szymanski@mhub.pl", "Marek", "Szymański", Roles.Technician, "Technik UR – mechanik", south, null, "man.png", onDuty: true);

            var marek = await CreateUserAsync("operator@mhub.pl", "Marek", "Nowak", Roles.Operator, "Operator • Linia L-1", north, pk01, "man.png");
            var anna = await CreateUserAsync("anna.wisniewska@mhub.pl", "Anna", "Wiśniewska", Roles.Operator, "Operator • Linia L-3", north, r02, "woman.png");
            var jan = await CreateUserAsync("jan.zielinski@mhub.pl", "Jan", "Zieliński", Roles.Operator, "Operator • Linia L-4", south, pt03, "man.png");
            var pawel = await CreateUserAsync("pawel.kozlowski@mhub.pl", "Paweł", "Kozłowski", Roles.Operator, "Operator • Magazyn Tech.", north, pl06, "man.png");
            var krzysztof = await CreateUserAsync("krzysztof.bak@mhub.pl", "Krzysztof", "Bąk", Roles.Operator, "Operator • Linia L-1 (zmiana B)", north, zg05, "man.png");
            var lis = await CreateUserAsync("tomasz.lis@mhub.pl", "Tomasz", "Lis", Roles.Operator, "Operator • Linia L-6", south, kr16, "man.png");
            var ewa = await CreateUserAsync("ewa.malinowska@mhub.pl", "Ewa", "Malinowska", Roles.Operator, "Operator • Linia L-3", north, pt01, "woman.png");
            var artur = await CreateUserAsync("artur.wozniak@mhub.pl", "Artur", "Woźniak", Roles.Operator, "Operator • Linia L-5", south, k04, "man.png");
            var kamil = await CreateUserAsync("kamil.wojcik@mhub.pl", "Kamil", "Wójcik", Roles.Operator, "Operator • Linia L-2", north, ph07, "man.png");

            var operators = new List<AppUser> { marek, anna, jan, pawel, krzysztof, lis, ewa, artur, kamil };
            var technicians = new List<AppUser> { piotr, tomasz, michal, szymanski };
            #endregion

            #region szablony awarii do historii
            var templates = new Dictionary<FailureCategory, FailureTemplate[]>
            {
                [mechanics] = new[]
                {
                    new FailureTemplate("Głośna praca łożyska napędu głównego, wyczuwalne drgania obudowy.", "Zużycie łożyska tocznego napędu.", "Wymiana łożyska, smarowanie, kontrola osiowania napędu.", "1x Łożysko 6205-2RS"),
                    new FailureTemplate("Skokowy ruch karetki, prowadnica liniowa się blokuje.", "Zanieczyszczenie prowadnicy i brak smarowania.", "Czyszczenie prowadnicy, smarowanie, regulacja luzu.", null),
                    new FailureTemplate("Pęknięty pas zębaty przenośnika, taśma stoi.", "Zmęczenie materiału pasa zębatego.", "Wymiana pasa zębatego, napięcie i test pracy.", "1x Pas zębaty HTD 8M"),
                    new FailureTemplate("Folia nie jest równo odcinana, postrzępione krawędzie.", "Stępiony nóż i luz na mocowaniu.", "Wymiana noża, regulacja luzu mocowania.", "1x Nóż zgrzewający")
                },
                [pneumatics] = new[]
                {
                    new FailureTemplate("Spadek ciśnienia w układzie, słyszalny wyciek powietrza.", "Nieszczelność złączki wtykowej.", "Wymiana złączki, test szczelności układu.", "1x Złączka QS-1/4-8"),
                    new FailureTemplate("Siłownik dociskowy pracuje z opóźnieniem.", "Zużyte uszczelnienia siłownika.", "Wymiana zestawu uszczelnień siłownika DSBC-50.", "1x Zestaw uszczelnień DSBC-50"),
                    new FailureTemplate("Zawór rozdzielający nie przełącza, cykl zatrzymany.", "Uszkodzona cewka zaworu 5/2.", "Wymiana cewki zaworu, test 20 cykli.", "1x Cewka 24 V DC")
                },
                [automation] = new[]
                {
                    new FailureTemplate("Robot zatrzymuje się z błędem pozycjonowania osi.", "Rozkalibrowany enkoder osi.", "Kalibracja osi i mastering robota, test programu.", null),
                    new FailureTemplate("Czujnik obecności detalu nie wykrywa produktu.", "Zabrudzona soczewka i przesunięty uchwyt czujnika.", "Czyszczenie i ustawienie czujnika, test 20 cykli.", null),
                    new FailureTemplate("Utrata komunikacji sterownika PLC z panelem HMI.", "Uszkodzony przewód Profinet.", "Wymiana przewodu Profinet, restart sterownika.", "1x Przewód Profinet 5 m")
                },
                [electrics] = new[]
                {
                    new FailureTemplate("Zadziałał wyłącznik silnikowy napędu przenośnika.", "Przeciążenie silnika – zablokowany przenośnik.", "Usunięcie blokady, pomiar prądów, reset zabezpieczenia.", null),
                    new FailureTemplate("Brak grzania szczęki zgrzewającej.", "Przepalona grzałka szczęki.", "Wymiana grzałki, kalibracja temperatury.", "1x Grzałka 400 W"),
                    new FailureTemplate("Falownik zgłasza błąd przeciążenia E-402.", "Zużyty wentylator chłodzący falownika.", "Wymiana wentylatora, czyszczenie radiatora.", "1x Wentylator 24 V")
                },
                [other] = new[]
                {
                    new FailureTemplate("Nietypowy hałas w obrębie osłony maszyny.", "Poluzowana osłona boczna.", "Dokręcenie i zabezpieczenie osłony.", null)
                }
            };

            FailureCategory PickCategory()
            {
                var roll = random.NextDouble();
                if (roll < 0.38) return mechanics;
                if (roll < 0.64) return pneumatics;
                if (roll < 0.86) return automation;
                if (roll < 0.98) return electrics;
                return other;
            }

            TicketPriority PickPriority()
            {
                var roll = random.NextDouble();
                if (roll < 0.08) return TicketPriority.Critical;
                if (roll < 0.35) return TicketPriority.High;
                if (roll < 0.80) return TicketPriority.Normal;
                return TicketPriority.Low;
            }
            #endregion

            #region funkcje budujące zgłoszenia
            TicketEvent Event(TicketEventType type, DateTime at, string title, AppUser? user, string? note = null) =>
                new TicketEvent { Type = type, CreatedAt = at, Title = title, User = user, Note = note };

            Ticket ClosedTicket(Machine machine, FailureCategory category, TicketPriority priority, AppUser reporter,
                AppUser technician, DateTime reported, int reactionMinutes, int repairMinutes,
                string description, string cause, string actions, string? parts, Rating rating)
            {
                var accepted = reported.AddMinutes(reactionMinutes);
                var started = accepted.AddMinutes(random.Next(2, 12));
                var ended = started.AddMinutes(repairMinutes);
                var closed = ended.AddMinutes(random.Next(20, 480));
                var ticket = new Ticket
                {
                    Machine = machine,
                    Category = category,
                    Priority = priority,
                    Reporter = reporter,
                    Technician = technician,
                    Description = description,
                    Status = TicketStatus.Closed,
                    ReportedAt = reported,
                    AcceptedAt = accepted,
                    RepairStartedAt = started,
                    RepairEndedAt = ended,
                    ClosedAt = closed,
                    RootCause = cause,
                    ActionsTaken = actions,
                    ReplacedParts = parts,
                    PartsSource = parts == null ? null : "Magazyn Techniczny M-1",
                    OperationalAfterRepair = true,
                    ClosureRating = rating
                };
                ticket.Events.Add(Event(TicketEventType.Created, reported, "Zgłoszenie zarejestrowane", reporter));
                ticket.Events.Add(Event(TicketEventType.Accepted, accepted, "Przyjęcie zlecenia przez serwisanta", technician));
                ticket.Events.Add(Event(TicketEventType.RepairStarted, started, "Rozpoczęcie naprawy", technician));
                ticket.Events.Add(Event(TicketEventType.Repaired, ended, "Zakończenie naprawy i test urządzenia", technician, $"Czas naprawy: {repairMinutes} min"));
                ticket.Events.Add(Event(TicketEventType.Closed, closed, "Weryfikacja i ostateczne zamknięcie", admin, $"Ocena naprawy: {(int)rating}/5"));
                return ticket;
            }

            Ticket NewTicket(Machine machine, FailureCategory category, TicketPriority priority, AppUser reporter,
                DateTime reported, string description)
            {
                var ticket = new Ticket
                {
                    Machine = machine,
                    Category = category,
                    Priority = priority,
                    Reporter = reporter,
                    Description = description,
                    Status = TicketStatus.New,
                    ReportedAt = reported
                };
                ticket.Events.Add(Event(TicketEventType.Created, reported, "Zgłoszenie zarejestrowane", reporter));
                ticket.Events.Add(Event(TicketEventType.Notification, reported.AddSeconds(48), "Powiadomiono dyżurnych serwisantów (panel serwisu)", null));
                return ticket;
            }
            #endregion

            var tickets = new List<Ticket>();

            #region historia ostatnich 11 miesięcy
            var historyStart = today.AddMonths(-11);
            var historyEnd = today.AddDays(-5);
            for (var day = historyStart; day < historyEnd; day = day.AddDays(1))
            {
                var weekend = day.DayOfWeek == DayOfWeek.Saturday || day.DayOfWeek == DayOfWeek.Sunday;
                var count = weekend ? random.Next(0, 3) : random.Next(1, 5);
                for (var i = 0; i < count; i++)
                {
                    var machine = machines[random.Next(machines.Count)];
                    var category = PickCategory();
                    var priority = PickPriority();
                    var reporter = operators[random.Next(operators.Count)];
                    var plantTechnicians = technicians.Where(t => t.PlantId == machine.Hall.Plant.PlantId).ToList();
                    var technician = plantTechnicians[random.Next(plantTechnicians.Count)];
                    var reported = day.AddHours(6).AddMinutes(random.Next(0, 15 * 60));
                    var variants = templates[category];
                    var template = variants[random.Next(variants.Length)];

                    if (random.NextDouble() < 0.03)
                    {
                        // Zgłoszenie odrzucone (np. duplikat)
                        var rejected = NewTicket(machine, category, priority, reporter, reported, template.Description);
                        rejected.Status = TicketStatus.Rejected;
                        rejected.ClosedAt = reported.AddMinutes(random.Next(15, 90));
                        rejected.Events.Add(Event(TicketEventType.Rejected, rejected.ClosedAt.Value,
                            "Zgłoszenie odrzucone", admin, "Duplikat wcześniejszego zgłoszenia."));
                        tickets.Add(rejected);
                        continue;
                    }

                    var reaction = priority == TicketPriority.Critical ? random.Next(3, 15) : random.Next(8, 45);
                    var repair = random.Next(12, priority == TicketPriority.Critical ? 150 : 95);
                    var rating = (Rating)random.Next(3, 6);
                    tickets.Add(ClosedTicket(machine, category, priority, reporter, technician, reported,
                        reaction, repair, template.Description, template.Cause, template.Actions, template.Parts, rating));
                }
            }
            #endregion

            #region zamknięte naprawy z ekranów projektu
            tickets.Add(ClosedTicket(pk01, mechanics, TicketPriority.Low, marek, piotr, today.AddDays(-24).AddHours(9).AddMinutes(15), 11, 14,
                "Głośna praca przekładni zębatej, wyczuwalny wzrost temperatury obudowy.", "Niski poziom oleju w przekładni.",
                "Uzupełnienie oleju smarowania przekładni zębatej", "0,5 l Olej przekładniowy CLP 220", Rating.Excellent));
            tickets.Add(ClosedTicket(pk01, automation, TicketPriority.Normal, marek, piotr, today.AddDays(-17).AddHours(11).AddMinutes(20), 9, 18,
                "Tacka nie jest wykrywana na wejściu pakowaczki, cykl zatrzymuje się.", "Zabrudzona i rozkalibrowana fotokomórka tacki.",
                "Czyszczenie i ponowna kalibracja fotokomórki tacki", null, Rating.Good));
            tickets.Add(ClosedTicket(zg02, other, TicketPriority.Normal, artur, szymanski, today.AddDays(-4).AddHours(9), 14, 26,
                "Zgrzewarka wyłącza się po kilku cyklach bez komunikatu.", "Poluzowany wtyk czujnika osłony.",
                "Zabezpieczenie wtyku czujnika osłony, test 30 cykli.", null, Rating.Good));
            tickets.Add(ClosedTicket(pt01, mechanics, TicketPriority.Low, ewa, piotr, today.AddDays(-4).AddHours(11).AddMinutes(15), 22, 31,
                "Rolki przenośnika piszczą przy rozruchu.", "Zużyte łożyska dwóch rolek.",
                "Wymiana dwóch rolek nośnych, regulacja napędu.", "2x Rolka nośna RM-50", Rating.Good));
            tickets.Add(ClosedTicket(kr16, electrics, TicketPriority.Critical, lis, tomasz, today.AddDays(-4).AddHours(14).AddMinutes(5), 4, 64,
                "Robot zatrzymany – zadziałało zabezpieczenie zasilania szafy sterowniczej.", "Uszkodzony zasilacz 24 V w szafie robota.",
                "Wymiana zasilacza 24 V, pomiary napięć, test programu spawania.", "1x Zasilacz 24 V / 10 A", Rating.Excellent));
            tickets.Add(ClosedTicket(pk01, mechanics, TicketPriority.High, krzysztof, michal, today.AddDays(-4).AddHours(15).AddMinutes(40), 7, 22,
                "Folia nie jest równo odcinana, postrzępione krawędzie zgrzewu.", "Stępiony nóż zgrzewający i luz na mocowaniu.",
                "Wymiana noża zgrzewającego folię, regulacja luzu", "1x Nóż zgrzewający N-400", Rating.Excellent));
            tickets.Add(ClosedTicket(k04, mechanics, TicketPriority.Low, artur, szymanski, today.AddDays(-1).AddHours(21).AddMinutes(10), 16, 25,
                "Zacięcie podajnika kartonów zbiorczych.", "Zdeformowana prowadnica podajnika.",
                "Prostowanie i regulacja prowadnicy podajnika kartonów.", null, Rating.Good));
            #endregion

            #region zgłoszenia w toku (ekrany: pulpit, rejestr, stanowisko serwisanta, operator)
            // ZG-05 – oczekuje na części
            var zgReported = now.AddHours(-26);
            var zgTicket = NewTicket(zg05, electrics, TicketPriority.High, krzysztof, zgReported,
                "Brak grzania szczęki lewej (grzałka). Zgrzew nie trzyma – temperatura szczęki ok. 60°C zamiast 180°C.");
            zgTicket.Technician = piotr;
            zgTicket.Status = TicketStatus.AwaitingParts;
            zgTicket.AcceptedAt = zgReported.AddMinutes(9);
            zgTicket.RepairStartedAt = zgReported.AddMinutes(20);
            zgTicket.RootCause = "Przepalona grzałka szczęki lewej (przerwa w uzwojeniu).";
            zgTicket.Events.Add(Event(TicketEventType.Accepted, zgTicket.AcceptedAt.Value, "Przyjęcie zlecenia przez serwisanta", piotr));
            zgTicket.Events.Add(Event(TicketEventType.Diagnosis, zgReported.AddMinutes(14), "Rozpoczęcie diagnozy – pomiar rezystancji grzałki", piotr));
            zgTicket.Events.Add(Event(TicketEventType.RepairStarted, zgTicket.RepairStartedAt.Value, "Rozpoczęcie naprawy", piotr));
            zgTicket.Events.Add(Event(TicketEventType.AwaitingParts, zgReported.AddMinutes(41), "Wstrzymano: oczekuje na części", piotr,
                "Brak grzałki w magazynie M-1. Złożono zamówienie ekspresowe."));
            tickets.Add(zgTicket);

            // PL-06 – przyjęte do realizacji
            var plReported = now.AddMinutes(-100);
            var plTicket = NewTicket(pl06, automation, TicketPriority.Normal, pawel, plReported,
                "Paletyzator nie rozpoznaje palety na wejściu – czujnik obecności zgłasza błąd, cykl stoi.");
            plTicket.Technician = piotr;
            plTicket.Status = TicketStatus.Accepted;
            plTicket.AcceptedAt = now.AddMinutes(-75);
            plTicket.Events.Add(Event(TicketEventType.Accepted, plTicket.AcceptedAt.Value, "Przyjęcie zlecenia przez serwisanta", piotr));
            tickets.Add(plTicket);

            // PT-01 – przydzielone, oczekuje na przyjęcie
            var ptReported = now.AddMinutes(-120);
            var ptTicket = NewTicket(pt01, electrics, TicketPriority.Normal, ewa, ptReported,
                "Silnik przenośnika mocno się nagrzewa, wyczuwalny zapach izolacji. Przenośnik pracuje na zmniejszonej prędkości.");
            ptTicket.Technician = michal;
            ptTicket.Status = TicketStatus.AwaitingAcceptance;
            ptTicket.Events.Add(Event(TicketEventType.Assigned, ptReported.AddMinutes(12), "Przydzielono serwisanta: Michał Kaczmarek", admin));
            tickets.Add(ptTicket);

            // PT-03 – naprawione, czeka na odbiór
            var beltReported = now.AddMinutes(-55);
            var beltTicket = NewTicket(pt03, mechanics, TicketPriority.Normal, marek, beltReported,
                "Niewielkie przetarcie krawędzi taśmy nośnej sekcji B. Prędkość ograniczona o 20%.");
            beltTicket.Technician = tomasz;
            beltTicket.Status = TicketStatus.Repaired;
            beltTicket.AcceptedAt = beltReported.AddMinutes(6);
            beltTicket.RepairStartedAt = beltReported.AddMinutes(10);
            beltTicket.RepairEndedAt = beltReported.AddMinutes(42);
            beltTicket.RootCause = "Przetarcie krawędzi taśmy przez rozregulowaną prowadnicę boczną.";
            beltTicket.ActionsTaken = "Regulacja prowadnicy bocznej, zabezpieczenie krawędzi taśmy, test 15 min pracy.";
            beltTicket.PartsSource = "Nie dotyczy";
            beltTicket.OperationalAfterRepair = true;
            beltTicket.Events.Add(Event(TicketEventType.Accepted, beltTicket.AcceptedAt.Value, "Przyjęcie zlecenia przez serwisanta", tomasz));
            beltTicket.Events.Add(Event(TicketEventType.RepairStarted, beltTicket.RepairStartedAt.Value, "Rozpoczęcie regulacji prowadnicy", tomasz));
            beltTicket.Events.Add(Event(TicketEventType.Repaired, beltTicket.RepairEndedAt.Value, "Naprawa zakończona, czeka na odbiór", tomasz, "Czas naprawy: 32 min"));
            beltTicket.Photos.Add(new TicketPhoto { FileName = "pt03_przed.jpg", Kind = PhotoKind.BeforeRepair, Caption = "Przetarta krawędź", AddedAt = beltReported.AddMinutes(1), AddedBy = marek.FullName });
            beltTicket.Photos.Add(new TicketPhoto { FileName = "pt03_po.jpg", Kind = PhotoKind.AfterRepair, Caption = "Prowadnica po regulacji", AddedAt = beltTicket.RepairEndedAt.Value, AddedBy = tomasz.FullName });
            tickets.Add(beltTicket);

            // R-02 – nowe zgłoszenie
            tickets.Add(NewTicket(r02, automation, TicketPriority.High, anna, now.AddMinutes(-31),
                "Błąd pozycjonowania osi J2 (kod alarmu SRVO-023). Robot zatrzymał się w pozycji pobierania detalu."));

            // PK-01 – awaria krytyczna w naprawie
            var pkReported = now.AddMinutes(-52);
            var pkTicket = NewTicket(pk01, pneumatics, TicketPriority.Critical, marek, pkReported,
                "Podczas cyklu zgrzewania folii nastąpił nagły spadek ciśnienia zasilania z 6.2 bar do 2.1 bar. Słychać głośny świst powietrza przy ramieniu dociskowym. Maszyna zatrzymała się awaryjnie (błąd HMI ALM-44: niewystarczające ciśnienie robocze).");
            pkTicket.Technician = piotr;
            pkTicket.Status = TicketStatus.InRepair;
            pkTicket.AcceptedAt = pkReported.AddMinutes(5).AddSeconds(40);
            pkTicket.RepairStartedAt = pkReported.AddMinutes(14).AddSeconds(20);
            pkTicket.RootCause = "Pęknięcie przewodu zasilającego PUR-8×1.25 na zgięciu prowadnika z powodu zmęczenia materiału.";
            pkTicket.ActionsTaken = "Demontaż uszkodzonego odcinka, zarobienie i ułożenie nowego przewodu Festo 2.5 m, wymiana złączki QS-1/4-8, test szczelności.";
            pkTicket.ReplacedParts = "1x Przewód PUR-8 (2.5 m), 1x Złączka QS-1/4-8";
            pkTicket.PartsSource = "Magazyn Techniczny M-1 (Regał R-04)";
            pkTicket.Events.Add(Event(TicketEventType.Accepted, pkTicket.AcceptedAt.Value, "Przyjęcie zlecenia przez serwisanta", piotr, "Szacowany czas dojścia na Halę A: 5 min."));
            pkTicket.Events.Add(Event(TicketEventType.Diagnosis, pkReported.AddMinutes(8).AddSeconds(15), "Rozpoczęcie diagnozy na maszynie", piotr));
            pkTicket.Events.Add(Event(TicketEventType.RepairStarted, pkTicket.RepairStartedAt.Value, "Rozpoczęcie wymiany przewodu", piotr, "Pobranie części z magazynu M-1."));
            pkTicket.Photos.Add(new TicketPhoto { FileName = "pk01_waz.jpg", Kind = PhotoKind.BeforeRepair, Caption = "Pęknięty wąż", AddedAt = pkReported.AddMinutes(1), AddedBy = marek.FullName });
            pkTicket.Photos.Add(new TicketPhoto { FileName = "pk01_hmi.jpg", Kind = PhotoKind.HmiPanel, Caption = "Błąd ALM-44", AddedAt = pkReported.AddMinutes(1), AddedBy = marek.FullName });
            tickets.Add(pkTicket);

            // PH-07 – nowa awaria krytyczna
            tickets.Add(NewTicket(ph07, mechanics, TicketPriority.Critical, kamil, now.AddMinutes(-12),
                "Wyciek oleju hydraulicznego spod siłownika głównego prasy, spadek siły nacisku do 60 t. Prasa zatrzymana."));

            // KR-16 – nowe zgłoszenie o niskim priorytecie
            tickets.Add(NewTicket(kr16, automation, TicketPriority.Low, lis, now.AddMinutes(-6),
                "Okresowy komunikat o przekroczeniu czasu cyklu na stanowisku spawania (alarm 1045)."));
            #endregion

            // Numeracja chronologiczna w obrębie roku: ZG-RRRR-NNNN
            foreach (var yearGroup in tickets.OrderBy(t => t.ReportedAt).GroupBy(t => t.ReportedAt.Year))
            {
                var sequence = 1;
                foreach (var ticket in yearGroup)
                {
                    ticket.Number = $"ZG-{yearGroup.Key}-{sequence++:0000}";
                }
            }

            db.Tickets.AddRange(tickets);
            await db.SaveChangesAsync();
            logger.LogInformation("Dodano {Count} zgłoszeń demonstracyjnych.", tickets.Count);
        }
    }
}
