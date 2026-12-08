using AppStarter.Application.Dtos.ApplicationRoles;
using AppStarter.Domain.Constants;
using System;
using System.Collections.Generic;
using System.Text;

namespace AppStarter.Application.Dtos.UserPermissions
{
    public class UserPermissionsDto
    {
        public IEnumerable<ApplicationRoleDto> Roles { get; set; }

        public List<PermissionGroup> PermissionGroups { get; set; } = [];

        public List<string> SelectedPermissions { get; set; } = [];

        public int SelectedRoleId { get; set; }
    }
}
