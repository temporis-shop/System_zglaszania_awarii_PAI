using MaintenanceHub.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace MaintenanceHub.Areas.Identity.Pages.Account
{
    // Własna strona logowania (zastępuje stronę z pakietu Identity UI)
    [AllowAnonymous]
    public class LoginModel : PageModel
    {
        private readonly SignInManager<AppUser> _signInManager;
        private readonly ILogger<LoginModel> _logger;

        public LoginModel(SignInManager<AppUser> signInManager, ILogger<LoginModel> logger)
        {
            _signInManager = signInManager;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? ReturnUrl { get; set; }

        [TempData]
        public string? ErrorMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Podaj adres e-mail.")]
            [EmailAddress(ErrorMessage = "Niepoprawny adres e-mail.")]
            [Display(Name = "Adres e-mail")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Podaj hasło.")]
            [DataType(DataType.Password)]
            [Display(Name = "Hasło")]
            public string Password { get; set; } = string.Empty;

            [Display(Name = "Zapamiętaj mnie na tym urządzeniu")]
            public bool RememberMe { get; set; }
        }

        public async Task OnGetAsync(string? returnUrl = null)
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                ModelState.AddModelError(string.Empty, ErrorMessage);
            }

            returnUrl ??= Url.Content("~/");

            // Wyczyszczenie zewnętrznego ciasteczka, aby zapewnić czysty proces logowania
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            returnUrl ??= Url.Content("~/");

            if (ModelState.IsValid)
            {
                var result = await _signInManager.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);
                if (result.Succeeded)
                {
                    _logger.LogInformation("Użytkownik {Email} zalogował się.", Input.Email);
                    return LocalRedirect(returnUrl);
                }
                if (result.IsLockedOut)
                {
                    _logger.LogWarning("Konto {Email} zostało zablokowane.", Input.Email);
                    ModelState.AddModelError(string.Empty, "Konto zostało tymczasowo zablokowane po kilku nieudanych próbach. Spróbuj ponownie za kilka minut.");
                    return Page();
                }
                ModelState.AddModelError(string.Empty, "Nieprawidłowy adres e-mail lub hasło.");
            }

            ReturnUrl = returnUrl;
            return Page();
        }
    }
}
