namespace AppStarter.Domain.Constants
{
    public static class RoleNames
    {
        // Staff roles: they sign in to the admin panel (AppStarter.Web).
        public const string SuperAdmin = "Super Admin";
        public const string Admin = "Admin";

        // End users: they register and sign in through the API (AppStarter.Api).
        // They are never shown on the staff screens and cannot open the admin panel.
        public const string User = "User";

        public static List<string> All =>
        [
            SuperAdmin,
            Admin,
            User
        ];
    }
}
