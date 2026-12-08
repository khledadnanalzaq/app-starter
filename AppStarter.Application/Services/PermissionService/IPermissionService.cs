using System.Security.Claims;

namespace AppStarter.Application.Services.PermissionService
{
    public interface IPermissionService
    {
        Task<List<string>> GetPermissionsByUserAsync(ClaimsPrincipal userPrincipal);

        Task<bool> HasPermissionAsync(ClaimsPrincipal userPrincipal, string permission);

        Task InvalidateUserPermissionCacheAsync(int userId);
    }
}
