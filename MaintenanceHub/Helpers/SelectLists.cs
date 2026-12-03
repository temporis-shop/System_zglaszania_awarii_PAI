using MaintenanceHub.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MaintenanceHub.Helpers
{
    // Listy rozwijane z grupowaniem według zakładu
    public static class SelectLists
    {
        public static List<SelectListItem> Halls(IEnumerable<Hall> halls, int? selected = null)
        {
            var groups = new Dictionary<int, SelectListGroup>();
            var items = new List<SelectListItem>();
            foreach (var hall in halls.OrderBy(h => h.Plant.Name).ThenBy(h => h.Name))
            {
                if (!groups.TryGetValue(hall.PlantId, out var group))
                {
                    group = new SelectListGroup { Name = hall.Plant.Name };
                    groups[hall.PlantId] = group;
                }
                items.Add(new SelectListItem
                {
                    Value = hall.HallId.ToString(),
                    Text = hall.Name,
                    Group = group,
                    Selected = hall.HallId == selected
                });
            }
            return items;
        }

        public static List<SelectListItem> Machines(IEnumerable<Machine> machines, int? selected = null)
        {
            var groups = new Dictionary<int, SelectListGroup>();
            var items = new List<SelectListItem>();
            foreach (var machine in machines.OrderBy(m => m.Hall.Plant.Name).ThenBy(m => m.Hall.Name).ThenBy(m => m.Code))
            {
                if (!groups.TryGetValue(machine.HallId, out var group))
                {
                    group = new SelectListGroup { Name = $"{machine.Hall.Plant.Name} • {machine.Hall.Name}" };
                    groups[machine.HallId] = group;
                }
                items.Add(new SelectListItem
                {
                    Value = machine.MachineId.ToString(),
                    Text = machine.Label + (string.IsNullOrEmpty(machine.Line) ? "" : $" (Linia {machine.Line})"),
                    Group = group,
                    Selected = machine.MachineId == selected
                });
            }
            return items;
        }

        public static List<SelectListItem> Users(IEnumerable<AppUser> users, string? selected = null) =>
            users.OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
                .Select(u => new SelectListItem
                {
                    Value = u.Id,
                    Text = u.FullName + (u.IsOnDuty ? " • dyżur" : ""),
                    Selected = u.Id == selected
                })
                .ToList();
    }
}
