using AppStarter.Application.Dtos.Banners;
using AppStarter.Application.Dtos.Category;
using AppStarter.Application.Dtos.Common.Pagination;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.Banners;
using AppStarter.Application.Services.Categories;
using AppStarter.Application.Services.PermissionService;
using AppStarter.Domain.Constants;
using AppStarter.Infrastructure.Services.Banners;
using AppStarter.Web.Controllers;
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
    public class CategoryController : BaseController
    {
        private readonly ICategoryService _categoryService;
        private readonly IPermissionService _permissionService;

        public CategoryController(
            ICategoryService categoryService,
            IPermissionService permissionService,
            ICompositeViewEngine viewEngine)
            : base(viewEngine)
        {
            _categoryService = categoryService;
            _permissionService = permissionService;
        }

        [Authorize(Policy = Categories.View)]
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [Authorize(Policy = Categories.View)]
        [AjaxOnly]
        [HttpPost] // display Categories DateTable
        public async Task<IActionResult> GetAll()
        {
            var inputSearch = Request.Form["search[value]"].ToString().Trim();
            var obj = !string.IsNullOrEmpty(inputSearch)
                ? JsonConvert.DeserializeObject<CategoryDto>(inputSearch) : new CategoryDto();

            var result = await _categoryService.GetAllAsync(new PagedResultRequestDto<CategoryDto>
            {
                SearchValue = obj,
                SortColumn = Request.Form[string.Concat("columns[", Request.Form["order[0][column]"], "][name]")],
                SortColumnDirection = Request.Form["order[0][dir]"],
                PageSize = int.Parse(Request.Form["length"]),
                Skip = int.Parse(Request.Form["start"])
            });

            HashSet<string> userPermissions = (await _permissionService.GetPermissionsByUserAsync(User)).ToHashSet();

            var data = result.Data.Select(category => new {
                category.Id,
                category.Name,
                category.Description,
                category.DisplayOrder,
                category.IsActive,
                Actions = RenderPartialViewToString("_TableActionsPartial", new TableActionViewModel
                {
                    Id = category.Id,
                    UserPermissions = userPermissions,
                    Actions = new List<TableActionItem>
                    {
                        new TableActionItem
                        {
                            Text = Global.Edit,
                            CssClass = "btn-active-color-warning bg-hover-light-warning",
                            IconSvg = SvgIcons.EditIcon,
                            ActionClass = "btnEdit",
                            PermissionName = Categories.Edit,
                        },
                        new TableActionItem {
                            Text = (bool)category.IsActive ? Global.Deactivate : Global.Activate,
                            CssClass = (bool)category.IsActive ? "btn-active-color-warning bg-hover-light-warning" : "btn-active-color-success bg-hover-light-success",
                            IconSvg = SvgIcons.ActivationIcon,
                            ActionClass = "btnToggleActivation",
                            PermissionName = Categories.Edit,
                        },
                        new TableActionItem
                        {
                            Text = Global.Delete,
                            CssClass = "btn-active-color-danger bg-hover-light-danger",
                            IconSvg = SvgIcons.DeleteIcon,
                            ActionClass = "btnDelete",
                            PermissionName = Categories.Delete,
                        }
                    }
                })
            });

            return Ok(new { recordsFiltered = result.TotalCount, result.TotalCount, data });
        }

        [Authorize(Policy = Categories.Create)]
        [HttpGet] // Get Create Modal
        public async Task<IActionResult> CreateModal()
        {
            return PartialView("_CreateEditModal", new CreateEditCategoryDto());
        }

        [Authorize(Policy = Categories.Create)]
        [AjaxOnly]
        [HttpPost] // Create New
        public async Task<OperationResult> Create(CreateEditCategoryDto input)
        {
            if (!ModelState.IsValid)
                return OperationResult.Failure(GetModelErrors());

            return await _categoryService.CreateAsync(input);
        }

        [Authorize(Policy = Categories.Edit)]
        [HttpGet] // Get Edit Modal
        public async Task<IActionResult> EditModal(int id)
        {
            var category = await _categoryService.GetByIdOrDefaultAsync(id);

            if (category == null || category.Id == 0)
                return Json(OperationResult.NotFound());

            return PartialView("_CreateEditModal", category);
        }

        [Authorize(Policy = Categories.Edit)]
        [AjaxOnly]
        [HttpPost] // Edit New
        public async Task<OperationResult> Edit(CreateEditCategoryDto input)
        {
            if (!ModelState.IsValid)
                return OperationResult.Failure(GetModelErrors());

            return await _categoryService.UpdateAsync(input);
        }

        [Authorize(Policy = Categories.Edit)]
        [AjaxOnly]
        [HttpPost] // Toggle Activation
        public async Task<OperationResult> ToggleActivation(int id)
        {
            return await _categoryService.ToggleActivationAsync(id);
        }

        [Authorize(Policy = Categories.Delete)]
        [AjaxOnly]
        [HttpDelete] // delete action
        public async Task<OperationResult> Delete(int id)
        {
            return await _categoryService.DeleteAsync(id);
        }
    }
}
