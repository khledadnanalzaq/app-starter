using AppStarter.Web.Controllers;
using AppStarter.Domain.Constants;
using AppStarter.Application.Dtos.ApplicationRoles;
using AppStarter.Application.Dtos.Common.Pagination;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.ApplicationRoles;
using AppStarter.Application.Services.PermissionService;
using AppStarter.Web.Filters;
using AppStarter.Web.ViewModel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Newtonsoft.Json;
using static AppStarter.Domain.Constants.PermissionNames;

namespace AppStarter.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = AreaPolicies.AdminArea)]
    public class RoleController : BaseController
    {
        private readonly IApplicationRolesService _applicationRolesService;
        private readonly IPermissionService _permissionService;
        public RoleController(
            IApplicationRolesService applicationRolesService,
            IPermissionService permissionService,
            ICompositeViewEngine viewEngine)
            : base(viewEngine)
        {
            _applicationRolesService = applicationRolesService;
            _permissionService = permissionService;
        }

        [Authorize(Policy = UserRoles.View)]
        [HttpGet] // Get Role Index View
        public IActionResult Index() => View();

        [Authorize(Policy = UserRoles.View)]
        [HttpPost] // display Role DateTable
        [AjaxOnly]
        public async Task<IActionResult> GetAll()
        {
            var inputSearch = Request.Form["search[value]"].ToString().Trim();
            var obj = !string.IsNullOrEmpty(inputSearch)
                ? JsonConvert.DeserializeObject<ApplicationRoleDto>(inputSearch) : new ApplicationRoleDto();

            var result = await _applicationRolesService.GetAllAsync(new PagedResultRequestDto<ApplicationRoleDto>
            {
                SearchValue = obj,
                SortColumn = Request.Form[string.Concat("columns[", Request.Form["order[0][column]"], "][name]")],
                SortColumnDirection = Request.Form["order[0][dir]"],
                PageSize = int.Parse(Request.Form["length"]),
                Skip = int.Parse(Request.Form["start"])
            });

            HashSet<string> userPermissions = (await _permissionService.GetPermissionsByUserAsync(User)).ToHashSet();

            var data = result.Data.Select(role => new
            {
                role.Id,
                role.Name,
                Actions = RenderPartialViewToString("_TableActionsPartial", new TableActionViewModel
                {
                    Id = role.Id,
                    UserPermissions = userPermissions,
                    Actions = new List<TableActionItem>
                    {
                        new TableActionItem
                        {
                            Text = Global.Edit,
                            CssClass = "btn-active-color-warning bg-hover-light-warning",
                            IconSvg = SvgIcons.EditIcon,
                            ActionClass = "btnEdit",
                            PermissionName = UserRoles.Edit,
                        },
                        new TableActionItem
                        {
                            Text = Global.Delete,
                            CssClass = "btn-active-color-danger bg-hover-light-danger",
                            IconSvg = SvgIcons.DeleteIcon,
                            ActionClass = "btnDelete",
                            PermissionName = UserRoles.Delete,
                        }
                    }
                })
            });

            return Ok(new { recordsFiltered = result.TotalCount, result.TotalCount, data });
        }

        [Authorize(Policy = UserRoles.Create)]
        [HttpGet] // Get Create Modal
        public IActionResult CreateModal()
        {
            return PartialView("_CreateEditModal", new CreateEditApplicationRoleDto());
        }

        [Authorize(Policy = UserRoles.Create)]
        [HttpPost] // Create New Role 
        [AjaxOnly]
        public async Task<OperationResult> Create(CreateEditApplicationRoleDto input)
        {
            ModelState.Remove("Id");

            if (!ModelState.IsValid)
                return OperationResult.Failure(GetModelErrors());

            return await _applicationRolesService.CreateAsync(input);
        }

        [Authorize(Policy = UserRoles.Edit)]
        [HttpGet] // Get Edit Modal
        public async Task<IActionResult> EditModal(int id)
        {
            var role = await _applicationRolesService.GetByIdOrDefaultAsync(id);

            if (role == null || role.Id == 0)
                return Json(OperationResult.Failure(Global.RoleNotFound));

            return PartialView("_CreateEditModal", role);
        }

        [Authorize(Policy = UserRoles.Edit)]
        [HttpPost] // Edit Role 
        [AjaxOnly]
        public async Task<OperationResult> Edit(CreateEditApplicationRoleDto input)
        {
            if (!ModelState.IsValid)
                return OperationResult.Failure(GetModelErrors());

            return await _applicationRolesService.UpdateAsync(input);
        }

        [Authorize(Policy = UserRoles.Delete)]
        [HttpDelete] // delete Role
        [AjaxOnly]
        public async Task<OperationResult> Delete(int id)
        {
            return await _applicationRolesService.DeleteAsync(id);
        }
    }
}
