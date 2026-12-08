using AppStarter.Application.Dtos.ApplicationRoles;

namespace AppStarter.Web.ViewModel.User
{
    public class IndexUserVM
    {
        public List<ApplicationRoleDto> Roles { get; set; }
        public string? CurrentUserFullName { get; set; }
    }
}
