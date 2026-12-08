using AppStarter.Application.Dtos.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace AppStarter.Application.Dtos.ApplicationRoles
{
    public class ApplicationRoleDto : SearchDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
}
