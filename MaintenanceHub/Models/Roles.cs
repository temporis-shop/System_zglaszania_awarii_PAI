namespace MaintenanceHub.Models
{
    // Nazwy ról przechowywanych w tabeli AspNetRoles
    public static class Roles
    {
        public const string Admin = "Administrator";
        public const string Technician = "Serwisant";
        public const string Operator = "Operator";

        // Kombinacje do atrybutu [Authorize(Roles = ...)]
        public const string AdminOrTechnician = Admin + "," + Technician;

        public static readonly string[] All = { Admin, Technician, Operator };
    }
}
