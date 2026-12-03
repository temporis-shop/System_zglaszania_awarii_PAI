using Microsoft.AspNetCore.Mvc;

namespace MaintenanceHub.Helpers
{
    public static class ControllerExtensions
    {
        // Powiadomienie „toast” wyświetlane po przekierowaniu (TempData)
        // type: success | info | warning | danger
        public static void Toast(this Controller controller, string type, string title, string message)
        {
            controller.TempData["ToastType"] = type;
            controller.TempData["ToastTitle"] = title;
            controller.TempData["ToastMessage"] = message;
        }

        // Bezpieczny powrót na lokalny adres lub na wskazaną akcję
        public static IActionResult RedirectLocal(this Controller controller, string? returnUrl, string action, object? routeValues = null)
        {
            if (!string.IsNullOrEmpty(returnUrl) && controller.Url.IsLocalUrl(returnUrl))
            {
                return controller.Redirect(returnUrl);
            }
            return controller.RedirectToAction(action, routeValues);
        }
    }
}
