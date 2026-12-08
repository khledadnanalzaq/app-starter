using AppStarter.Application.Dtos.UserPermissions;
using System;
using System.Collections.Generic;
using System.Text;

namespace AppStarter.Application.Services.UserPermissions
{
    public interface IUserPermissionsService
    {
        Task<UserPermissionsDto> GetPermissionsPageDataAsync();
        Task<List<string>> GetPermissionsForRoleAsync(int roleId);
        Task<OperationResult> AssignPermissionsAsync(int roleId, List<string> permissionNames);
    }
}
    