using AppStarter.Domain.Constants;
using Microsoft.AspNetCore.Authorization;

namespace AppStarter.Infrastructure.Identity.AuthHelpers
{
    public static class PermissionPolicies
    {
        /// <summary>
        /// One policy per permission in PermissionNames, named after it ("Banners.View", "Users.Edit", ...).
        /// So a controller just writes [Authorize(Policy = PermissionNames.Banners.View)].
        /// </summary>
        public static void AddPermissionPolicies(this AuthorizationOptions options)
        {
            foreach (var permission in PermissionNames.AllPermissions)
            {
                options.AddPolicy(permission, policy => policy.Requirements.Add(new PermissionRequirement(permission)));
            }
        }
    }
}
