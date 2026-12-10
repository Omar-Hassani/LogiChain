namespace LogiChain.Helpers
{
    public static class Roles
    {
        public const string Admin = "Admin";
        public const string Dispatcher = "Dispatcher";
        public const string Driver = "Driver";

        public const string Staff = Admin + "," + Dispatcher;
        public const string All = Admin + "," + Dispatcher + "," + Driver;

        public static readonly string[] Names = { Admin, Dispatcher, Driver };

        public static string DisplayName(string? role) => role switch
        {
            Admin => "مدير النظام",
            Dispatcher => "موظف عمليات",
            Driver => "سائق",
            _ => "بدون صلاحية"
        };
    }
}
