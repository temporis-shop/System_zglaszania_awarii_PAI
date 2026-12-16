using MaintenanceHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace MaintenanceHub.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;

        public HomeController(UserManager<AppUser> userManager, SignInManager<AppUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        // Strona startowa – przekierowanie do panelu odpowiedniego dla roli
        public async Task<IActionResult> Index()
        {
            if (User.IsInRole(Roles.Admin)) return RedirectToAction("Index", "Dashboard");
            if (User.IsInRole(Roles.Technician)) return RedirectToAction("Index", "Technician");
            if (User.IsInRole(Roles.Operator)) return RedirectToAction("Index", "Operator");

            // Konto bez roli (np. po samodzielnej rejestracji) otrzymuje rolę operatora
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            await _userManager.AddToRoleAsync(user, Roles.Operator);
            await _signInManager.RefreshSignInAsync(user);
            return RedirectToAction("Index", "Operator");
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
