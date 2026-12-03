using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace MaintenanceHub.Helpers
{
    // Odczyt nazw z atrybutu [Display] dla typów wyliczeniowych
    public static class EnumExtensions
    {
        public static string GetDisplayName(this Enum value)
        {
            var attribute = GetDisplayAttribute(value);
            return attribute?.GetName() ?? value.ToString();
        }

        public static string GetShortName(this Enum value)
        {
            var attribute = GetDisplayAttribute(value);
            return attribute?.GetShortName() ?? attribute?.GetName() ?? value.ToString();
        }

        private static DisplayAttribute? GetDisplayAttribute(Enum value)
        {
            var member = value.GetType().GetMember(value.ToString()).FirstOrDefault();
            return member?.GetCustomAttribute<DisplayAttribute>();
        }
    }
}
