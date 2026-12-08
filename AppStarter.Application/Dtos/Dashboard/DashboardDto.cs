namespace AppStarter.Application.Dtos.Dashboard
{
    public class DashboardDto
    {
        public string UserFullName { get; set; } = string.Empty;

        public int StaffCount { get; set; }        // users who sign in to the admin panel
        public int EndUsersCount { get; set; }     // users with the "User" role (they use the API)
        public int RolesCount { get; set; }
        public int ActiveBannersCount { get; set; }
        public int BannersCount { get; set; }
    }
}
