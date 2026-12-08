using AppStarter.Application.Services;
using AppStarter.Application.Services.UserPermissions;
using AppStarter.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static AppStarter.Domain.Constants.PermissionNames;

namespace AppStarter.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = AreaPolicies.AdminArea)]
    public class UserPermissionsController : Controller
    {
        private readonly IUserPermissionsService _userPermissionsService;

        public UserPermissionsController(IUserPermissionsService userPermissionsService)
        {
            _userPermissionsService = userPermissionsService;
        }

        [Authorize(Policy = UsersPermissions.View)]
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var data = await _userPermissionsService.GetPermissionsPageDataAsync();
            return View(data);
        }

        [Authorize(Policy = UsersPermissions.View)]
        [HttpGet]
        public async Task<IActionResult> GetPermissionsByRoleId(int roleId)
        {
            var permissions = await _userPermissionsService.GetPermissionsForRoleAsync(roleId);
            return Json(permissions);
        }

        [Authorize(Policy = UsersPermissions.Edit)]
        [HttpPost]
        public async Task<OperationResult> SaveRolePermissions(int roleId, List<string> permissions)
        {
            return await _userPermissionsService.AssignPermissionsAsync(roleId, permissions);
        }
    }
}