# MAINTENANCE HUB – System Zgłaszania i Obsługi Awarii

Aplikacja internetowa ASP.NET Core MVC (.NET 8) zbudowana na podstawie projektu Figma
„MAINTENANCE HUB – System Obsługi Awarii”. Technologia i konwencje są zgodne z materiałami
z modułów 2 i 3: Identity z klasą `AppUser`, EF Core z relacjami w Fluent API, adnotacje
walidacyjne, struktura `wwwroot`, fonty z Google Fonts i ikony Bootstrap Icons.

## Uruchomienie w Visual Studio

1. Wymagany jest Visual Studio 2022 (17.8 lub nowszy) z obciążeniem
   **ASP.NET i tworzenie aplikacji internetowych** (zawiera .NET 8 SDK i SQL Server LocalDB).
2. Otwórz plik `MaintenanceHub.sln`. Pakiety NuGet przywrócą się automatycznie.
3. Uruchom aplikację klawiszem **F5**.

Przy pierwszym uruchomieniu aplikacja sama tworzy bazę `MaintenanceHub` w LocalDB
(ciąg połączenia znajdziesz w `appsettings.json`). Dodaje też role, użytkowników i dane
demonstracyjne: około 11 miesięcy historii awarii oraz bieżące zgłoszenia z ekranów Figmy.

### Błąd przy starcie: kod -2147450730 (0x80008096)

Ten kod oznacza, że na komputerze nie ma wymaganej wersji środowiska .NET (najczęściej przy Visual Studio 2026 zainstalowanym tylko z .NET 10).
Projekt ma ustawione `<RollForward>Major</RollForward>`, więc uruchomi się na nowszym środowisku .NET.
Alternatywnie doinstaluj **ASP.NET Core Runtime 8.0**: Visual Studio Installer → Modyfikuj → Pojedyncze składniki → „Środowisko uruchomieniowe .NET 8.0”.
Listę zainstalowanych środowisk pokaże polecenie `dotnet --list-runtimes` (Narzędzia → Wiersz polecenia → Terminal dla deweloperów).

### Konta demonstracyjne (hasło dla wszystkich: `Haslo123!`)

| Rola | Login | Panel |
|---|---|---|
| Administrator | `admin@mhub.pl` | Pulpit, rejestr zgłoszeń, zakłady, urządzenia, katalog awarii, serwisanci, użytkownicy, raporty |
| Serwisant | `technik@mhub.pl` | Stanowisko robocze, nowe zgłoszenia (SLA), moje zadania, historia napraw, dokumentacja DTR |
| Operator | `operator@mhub.pl` | Strona główna, zgłoszenie awarii (ekran mobilny), moje zgłoszenia, historia, pomoc |

Pozostali użytkownicy (np. `tomasz.lewandowski@mhub.pl`, `anna.wisniewska@mhub.pl`) mają to samo hasło.
Na stronie logowania (w trybie Development) konta można wybrać jednym kliknięciem.

### Migracje (opcjonalnie, jak w module 3)

Domyślnie baza powstaje z modelu (`EnsureCreated`). Aby pracować na migracjach, wpisz
w **Konsoli Menedżera pakietów**:

```
Drop-Database
Add-Migration Init
Update-Database
```

Od tej chwili aplikacja przy starcie wywołuje `Migrate()` (zob. `Data/DbSeeder.cs`).

## Obieg zgłoszenia

`Nowe` → (przydział przez administratora: `Oczekuje na przyjęcie`) → `Przyjęte` → `Diagnoza` →
`W naprawie` ⇄ `Oczekuje na części` → `Naprawione (weryfikacja)` → `Zamknięte` (ocena 1–5)
lub `Odrzucone`.

Każda zmiana zapisuje się w niezmiennej historii (Audit Trail). Zgłoszenie krytyczne (P1)
zatrzymuje maszynę, a zakończona naprawa z potwierdzoną sprawnością przywraca jej stan
„Praca normalna”.

## Struktura projektu

| Katalog | Zawartość |
|---|---|
| `Models` | Encje: `AppUser`, `Plant` (zakład), `Hall` (hala), `Machine`, `FailureCategory`, `Ticket`, `TicketEvent`, `TicketPhoto`; typy wyliczeniowe; `ViewModels` |
| `Data` | `ApplicationDbContext` (relacje 1-do-wielu w Fluent API, zasady kasowania), `DbSeeder` |
| `Services` | `TicketService`: numeracja ZG-RRRR-NNNN, historia, zapis zdjęć i dokumentacji |
| `Controllers` | Dashboard, Tickets, Technician, Operator, Plants, Machines, Categories, Users, Technicians, Reports |
| `ViewComponents` | Menu boczne i dolny pasek nawigacji zależne od roli |
| `Views` | Widoki Razor; `Shared/_Layout.cshtml`, `_LoginPartial.cshtml`, karty SLA, tabela zadań, okna dialogowe |
| `Areas/Identity` | Własna strona logowania; pozostałe strony Identity pochodzą z pakietu UI |
| `wwwroot/css/site.css` | Design system z Figmy: tokeny kolorów, typografia, przyciski, pola, plakietki, toasty, układ responsywny |
| `wwwroot/graphic` | Logo „MH” (SVG/PNG) |
| `wwwroot/img`, `img/mini` | Zdjęcia dołączane do zgłoszeń (+ `brak.jpg`) |
| `wwwroot/photo`, `photo/mini` | Awatary użytkowników |
| `wwwroot/docs` | Dokumentacja DTR maszyn (PDF) |

## Responsywność

- **≥ 1200 px** (komputer): stałe menu boczne, 6 kafelków KPI, układy dwukolumnowe.
- **768–1199 px** (tablet poziomo i pionowo): menu wysuwane przyciskiem ☰, większe pola dotykowe (44 px), dwie kolumny od 992 px.
- **< 768 px** (telefon): dolny pasek nawigacji jak w projekcie mobilnym, 2 kafelki KPI w rzędzie, formularz zgłoszenia na pełną szerokość.

## Różnice względem materiałów i projektu

- **Font:** projekt Figma używa kroju **Inter**, dlatego to on jest podpięty z Google Fonts (sposób jak w module 2).
  Aby wrócić do pary Oswald/Roboto z modułu 2, zmień zmienne `--font-head` i `--font-body` w `wwwroot/css/site.css`
  i link do fontów w `Views/Shared/_Layout.cshtml`.
- **Imię i nazwisko:** walidacja używa jawnych klas liter `[A-ZĄĆĘŁŃÓŚŹŻ]...` (wariant z modułu 3).
  Zapis `\p{Lu}` działa w C#, ale walidacja w przeglądarce (JavaScript) odrzuca z nim poprawne imiona.
- **Daty** zapisywane są jako `DateTime.Now` (czas lokalny zakładu).
- **Eksport:** przycisk z Figmy „Eksportuj XLS/PDF” zapisuje plik **CSV** z bieżącymi filtrami
  (UTF-8, średniki – otwiera się bezpośrednio w Excelu). Raporty można wydrukować lub zapisać do PDF przyciskiem „Drukuj”.
- **Powiadomienia:** aplikacja nie wysyła SMS ani Push. Nowe zgłoszenia pojawiają się w panelu
  serwisantów z licznikiem w menu, a historia zgłoszenia zapisuje to jako wpis „Powiadomiono dyżurnych serwisantów”.
- **Grafiki demonstracyjne:** zdjęcia przy zgłoszeniach i pliki PDF w `wwwroot/docs` to materiały poglądowe.
  Awatary `man.png`, `woman.png`, `user.png` oraz `brak.jpg` pochodzą z plików projektu ZAK.
