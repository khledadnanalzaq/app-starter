using AppStarter.Application.Dtos.ApplicationRoles;
using AppStarter.Application.Dtos.UserPermissions;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.PermissionService;
using AppStarter.Application.Services.UserPermissions;
using AppStarter.Domain.Constants;
using AppStarter.Infrastructure.DbContext;
using AppStarter.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace AppStarter.Infrastructure.Services.UserPermissions
{
    public class UserPermissionsService : IUserPermissionsService
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IPermissionService _permissionService;
        private readonly ILogger<UserPermissionsService> _logger;

        public UserPermissionsService(
            ApplicationDbContext dbContext,
            RoleManager<ApplicationRole> roleManager,
            UserManager<ApplicationUser> userManager,
            IPermissionService permissionService,
            ILogger<UserPermissionsService> logger)
        {
            _dbContext = dbContext;
            _roleManager = roleManager;
            _userManager = userManager;
            _permissionService = permissionService;
            _logger = logger;
        }

        public async Task<UserPermissionsDto> GetPermissionsPageDataAsync()
        {
            // No role is selected when the page opens, so nothing is ticked until the user picks one.
            var roles = await _dbContext.Roles
                .AsNoTracking()
                .Where(r => r.Name != RoleNames.SuperAdmin)
                .Where(r => r.Name != RoleNames.User)
                .Select(role => new ApplicationRoleDto
                {
                    Id = role.Id,
                    Name = role.Name ?? string.Empty
                })
                .ToListAsync();

            return new UserPermissionsDto
            {
                Roles = roles,
                PermissionGroups = PermissionNames.GetGroupedPermissions(),
                SelectedPermissions = [],
                SelectedRoleId = 0
            };
        }

        public async Task<List<string>> GetPermissionsForRoleAsync(int roleId)
        {
            return await _dbContext.RolePermissions
                .Where(rp => rp.RoleId == roleId)
                .Select(rp => rp.Permission.Name)
                .ToListAsync();
        }

        /// <summary>
        /// Replaces the set of permissions assigned to a role with the provided list.
        /// Invalidates the cached permissions of every user currently in this role,
        /// so their access reflects the change on their next request.
        /// Runs inside a database transaction — if any step fails, all changes are rolled back.
        /// </summary>
        public async Task<OperationResult> AssignPermissionsAsync(int roleId, List<string> permissionNames)
        {
            if (roleId <= 0)
                return OperationResult.Failure(Global.EmptyInput);

            await using var transaction = await _dbContext.Database.BeginTransactionAsync();

            try
            {
                var role = await _dbContext.Roles
                    .Include(r => r.RolePermissions)
                    .FirstOrDefaultAsync(r => r.Id == roleId);

                if (role == null)
                    return OperationResult.Failure(Global.RoleNotFound);

                var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name!);

                await Task.WhenAll(
                    usersInRole.Select(u => _permissionService.InvalidateUserPermissionCacheAsync(u.Id))
                );

                var allPermissionNames = await _dbContext.Permissions
                    .Select(p => p.Name)
                    .ToListAsync();

                var validPermissions = permissionNames.Intersect(allPermissionNames).ToList();

                _dbContext.RolePermissions.RemoveRange(role.RolePermissions);

                var newRolePermissions = await _dbContext.Permissions
                    .Where(p => validPermissions.Contains(p.Name))
                    .Select(p => new RolePermission { RoleId = roleId, PermissionId = p.Id })
                    .ToListAsync();

                await _dbContext.RolePermissions.AddRangeAsync(newRolePermissions);
                await _dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error occurred while assigning permissions to role {RoleId}.", roleId);
                return OperationResult.Failure(Global.ErrorOccured);
            }
        }
    }
}
