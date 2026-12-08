using AppStarter.Application.Dtos.ApplicationRoles;
using AppStarter.Application.Dtos.ApplicationUsers;

namespace AppStarter.Web.ViewModel.User
{
    public class CreateEditUserVM
    {
        public CreateEditApplicationUserDto User { get; set; }
        public List<ApplicationRoleDto> Roles { get; set; }
    }
}
