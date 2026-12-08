using AppStarter.Application.Dtos.Dashboard;
using AppStarter.Application.Services.Dashboards;
using AppStarter.Domain.Constants;
using AppStarter.Infrastructure.DbContext;
using AppStarter.Infrastructure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AppStarter.Infrastructure.Services.Dashboards
{
    public class DashboardService : IDashboardService
    {
        private readonly ApplicationDbContext _db;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly UserManager<ApplicationUser> _userManager;

        public DashboardService(
            ApplicationDbContext db,
            IHttpContextAccessor httpContextAccessor,
            UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _httpContextAccessor = httpContextAccessor;
            _userManager = userManager;
        }

        public async Task<DashboardDto> GetData()
        {
            var userName = _httpContextAccessor.HttpContext?.User?.Identity?.Name ?? string.Empty;
            var user = await _userManager.FindByNameAsync(userName);

            var endUserRoleId = await _db.Roles
                .Where(r => r.Name == RoleNames.User)
                .Select(r => r.Id)
                .FirstOrDefaultAsync();

            // Deleted users are already hidden by the query filter (see ApplicationUserConfiguration).
            var endUsersCount = await _db.Users
                .CountAsync(u => _db.UserRoles.Any(ur => ur.UserId == u.Id && ur.RoleId == endUserRoleId));

            return new DashboardDto
            {
                UserFullName = user?.FullName ?? userName,
                EndUsersCount = endUsersCount,
                StaffCount = await _db.Users.CountAsync() - endUsersCount,
                RolesCount = await _db.Roles.CountAsync(r => r.Name != RoleNames.User),
                BannersCount = await _db.Banners.CountAsync(),
                ActiveBannersCount = await _db.Banners.CountAsync(b => b.IsActive),
            };
        }
    }
}
