using AppStarter.Web.Controllers;
﻿using AppStarter.Application.Dtos.ApplicationUsers;
using AppStarter.Application.Dtos.Common.Pagination;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.ApplicationUsers;
using AppStarter.Application.Services.PermissionService;
using AppStarter.Domain.Constants;
using AppStarter.Infrastructure.Identity;
using AppStarter.Web.Filters;
using AppStarter.Web.ViewModel;
using AppStarter.Web.ViewModel.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Newtonsoft.Json;
using System.Security.Claims;
using static AppStarter.Domain.Constants.PermissionNames;

namespace AppStarter.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = AreaPolicies.AdminArea)]
    public class UserController : BaseController
    {
        private readonly IApplicationUsersService _applicationUsersService;
        private readonly IPermissionService _permissionService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly string? _seedEmail;

        public UserController(
            IApplicationUsersService applicationUsersService,
            IPermissionService permissionService,
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration,
            ICompositeViewEngine viewEngine)
            : base(viewEngine)
        {
            _seedEmail = configuration["Seed:SuperAdminEmail"]?.Trim();
            _applicationUsersService = applicationUsersService;
            _permissionService = permissionService;
            _userManager = userManager;
        }

        [Authorize(Policy = Users.View)]
        [HttpGet] // Get User Index View
        public async Task<IActionResult> Index()
        {
            var fullName = await _applicationUsersService.GetCurrentUserFullNameAsync();

            return View(new IndexUserVM
            {
                Roles = await _applicationUsersService.GetRolesAsync(),
                CurrentUserFullName = fullName
            });
        }

        [Authorize(Policy = Users.View)]
        [HttpPost] // display User DateTable
        [AjaxOnly]
        public async Task<IActionResult> GetAll()
        {
            var inputSearch = Request.Form["search[value]"].ToString().Trim();
            var obj = !string.IsNullOrEmpty(inputSearch)
                ? JsonConvert.DeserializeObject<ApplicationUserDto>(inputSearch) : new ApplicationUserDto();

            var result = await _applicationUsersService.GetAllAsync(new PagedResultRequestDto<ApplicationUserDto>
            {
                SearchValue = obj,
                SortColumn = Request.Form[string.Concat("columns[", Request.Form["order[0][column]"], "][name]")],
                SortColumnDirection = Request.Form["order[0][dir]"],
                PageSize = int.Parse(Request.Form["length"]),
                Skip = int.Parse(Request.Form["start"])
            });

            HashSet<string> userPermissions = (await _permissionService.GetPermissionsByUserAsync(User)).ToHashSet();

            var currentUserId = _userManager.GetUserId(User);
            ApplicationUser? currentUser = await _userManager.GetUserAsync(User);
            string? currentUserRole = (await _userManager.GetRolesAsync(currentUser!)).FirstOrDefault();

            var data = result.Data.Select(user =>
            {
                bool isSelf = user.Id.ToString() == currentUserId;
                bool isRoleProtected = currentUserRole != RoleNames.SuperAdmin && user.RoleName == RoleNames.SuperAdmin;
                // The first Super Admin (the account created by the seeder from Seed:SuperAdminEmail) can't be changed from the screens.
                bool isDefaultSuperAdmin = !string.IsNullOrEmpty(_seedEmail)
                    && (string.Equals(user.UserName, _seedEmail, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(user.Email, _seedEmail, StringComparison.OrdinalIgnoreCase));
                bool disableActions = isSelf || isRoleProtected || isDefaultSuperAdmin;

                return new
                {
                    user.Id,
                    user.ProfilePhotoPath,
                    user.FullName,
                    user.UserName,
                    user.RoleName,
                    user.Gender,
                    user.IsActive,
                    Actions = RenderPartialViewToString("_TableActionsPartial", new TableActionViewModel
                    {
                        Id = user.Id,
                        UserPermissions = userPermissions,
                        Actions = new List<TableActionItem>
                        {
                            new TableActionItem
                            {
                                Text = Global.Edit,
                                CssClass = "btn-active-color-warning bg-hover-light-warning",
                                IconSvg = SvgIcons.EditIcon,
                                ActionClass = "btnEdit",
                                PermissionName = Users.Edit,
                                IsDisabled = disableActions,
                            },
                            new TableActionItem {
                                Text = (bool)user.IsActive ? Global.Deactivate : Global.Activate,
                                CssClass = (bool)user.IsActive ? "btn-active-color-warning bg-hover-light-warning" : "btn-active-color-success bg-hover-light-success",
                                IconSvg = SvgIcons.ActivationIcon,
                                ActionClass = "btnToggleActivation",
                                PermissionName = Users.Edit,
                                IsDisabled = disableActions,
                            },
                            new TableActionItem
                            {
                                Text = Global.Delete,
                                CssClass = "btn-active-color-danger bg-hover-light-danger",
                                IconSvg = SvgIcons.DeleteIcon,
                                ActionClass = "btnDelete",
                                PermissionName = Users.Delete,
                                IsDisabled = disableActions,
                            }
                        },
                    })
                };
            });

            return Ok(new { recordsFiltered = result.TotalCount, result.TotalCount, data });
        }

        [Authorize(Policy = Users.Create)]
        [HttpGet] // Get Create Modal
        public async Task<IActionResult> CreateModal()
        {
            return PartialView("_CreateEditModal", new CreateEditUserVM
            {
                Roles = await _applicationUsersService.GetRolesAsync()
            });
        }

        [Authorize(Policy = Users.Create)]
        [HttpPost] // Create New User 
        [AjaxOnly]
        public async Task<OperationResult> Create(CreateEditApplicationUserDto input)
        {
            ModelState.Remove("Id");

            if (!ModelState.IsValid)
                return OperationResult.Failure(GetModelErrors());

            return await _applicationUsersService.CreateAsync(input);
        }

        [Authorize(Policy = Users.Edit)]
        [HttpGet] // Get Edit Modal
        public async Task<IActionResult> EditModal(int id)
        {
            var user = await _applicationUsersService.GetByIdOrDefaultAsync(id);

            if (user == null || user.Id == 0)
                return Json(OperationResult.Failure(Global.UserNotFound));

            var roles = await _applicationUsersService.GetRolesAsync();
            return PartialView("_CreateEditModal", new CreateEditUserVM { User = user, Roles = roles });
        }

        [Authorize(Policy = Users.Edit)]
        [HttpPost] // Edit User 
        [AjaxOnly]
        public async Task<OperationResult> Edit(CreateEditApplicationUserDto input)
        {
            ModelState.Remove("Password");
            ModelState.Remove("ConfirmPassword");

            if (!ModelState.IsValid)
                return OperationResult.Failure(GetModelErrors());

            return await _applicationUsersService.UpdateAsync(input);
        }

        [Authorize(Policy = Users.Edit)]
        [HttpPost] // Toggle Activation
        [AjaxOnly]
        public async Task<OperationResult> ToggleActivation(int id)
        {
            return await _applicationUsersService.ToggleActivationAsync(id);
        }

        [Authorize(Policy = Users.Delete)]
        [HttpDelete] // delete User
        [AjaxOnly]
        public async Task<OperationResult> Delete(int id)
        {
            return await _applicationUsersService.DeleteAsync(id);
        }

        [HttpGet]  // display my profile User page
        public async Task<IActionResult> MyProfileModal()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null)
                return Json(OperationResult.Failure(Global.UserNotFound));

            var myProfileDto = await _applicationUsersService.GetMyProfileAsync(userId);
            return PartialView("_MayProfileModal", myProfileDto);
        }

        [AjaxOnly]
        [HttpPost] // Update my profile User
        public async Task<OperationResult> MyProfile(MyProfileDto input)
        {
            if (!ModelState.IsValid)
                return OperationResult.Failure(GetModelErrors());

            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            return await _applicationUsersService.EditMyProfileAsync(userId, input);
        }

        [HttpGet] // display Change Password page
        public async Task<IActionResult> ChangePasswordModal()
        {
            return PartialView("_ChangePasswordModal", new ChangePasswordDto()); ;
        }

        [AjaxOnly]
        [HttpPost] // Change Password
        public async Task<OperationResult> ChangePassword(ChangePasswordDto input)
        {
            if (!ModelState.IsValid)
                return OperationResult.Failure(GetModelErrors());

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return await _applicationUsersService.ChangePasswordAsync(userId, input);
        }
    }
}
