using AppStarter.Application.Dtos.Common.Pagination;
using AppStarter.Application.Dtos.Product;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.PermissionService;
using AppStarter.Application.Services.Products;
using AppStarter.Domain.Constants;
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
        public class ProductController : BaseController
        {
            private readonly IProductService _productService;
            private readonly IPermissionService _permissionService;

            public ProductController(
                IProductService productService,
                IPermissionService permissionService,
                ICompositeViewEngine viewEngine)
                : base(viewEngine)
            {
                _productService = productService;
                _permissionService = permissionService;
            }

            [Authorize(Policy = Products.View)]
            [HttpGet]
            public IActionResult Index()
            {
                return View();
            }

            [Authorize(Policy = Products.View)]
            [AjaxOnly]
            [HttpPost] // display Products DateTable
            public async Task<IActionResult> GetAll()
            {
                var inputSearch = Request.Form["search[value]"].ToString().Trim();
                var obj = !string.IsNullOrEmpty(inputSearch)
                    ? JsonConvert.DeserializeObject<ProductDto>(inputSearch) : new ProductDto();

                var result = await _productService.GetAllAsync(new PagedResultRequestDto<ProductDto>
                {
                    SearchValue = obj,
                    SortColumn = Request.Form[string.Concat("columns[", Request.Form["order[0][column]"], "][name]")],
                    SortColumnDirection = Request.Form["order[0][dir]"],
                    PageSize = int.Parse(Request.Form["length"]),
                    Skip = int.Parse(Request.Form["start"])
                });

                HashSet<string> userPermissions = (await _permissionService.GetPermissionsByUserAsync(User)).ToHashSet();

                var data = result.Data.Select(product => new {
                    product.Id,
                    product.Name,
                    product.Description,
                    product.Price,
                    product.StockQuantity,
                    product.CategoryName,
                    product.IsActive,
                    Actions = RenderPartialViewToString("_TableActionsPartial", new TableActionViewModel
                    {
                        Id = product.Id,
                        UserPermissions = userPermissions,
                        Actions = new List<TableActionItem>
                    {
                        new TableActionItem
                        {
                            Text = Global.Edit,
                            CssClass = "btn-active-color-warning bg-hover-light-warning",
                            IconSvg = SvgIcons.EditIcon,
                            ActionClass = "btnEdit",
                            PermissionName = Products.Edit,
                        },
                        new TableActionItem {
                            Text = (bool)product.IsActive ? Global.Deactivate : Global.Activate,
                            CssClass = (bool)product.IsActive ? "btn-active-color-warning bg-hover-light-warning" : "btn-active-color-success bg-hover-light-success",
                            IconSvg = SvgIcons.ActivationIcon,
                            ActionClass = "btnToggleActivation",
                            PermissionName = Products.Edit,
                        },
                        new TableActionItem
                        {
                            Text = Global.Delete,
                            CssClass = "btn-active-color-danger bg-hover-light-danger",
                            IconSvg = SvgIcons.DeleteIcon,
                            ActionClass = "btnDelete",
                            PermissionName = Products.Delete,
                        }
                    }
                    })
                });

                return Ok(new { recordsFiltered = result.TotalCount, result.TotalCount, data });
            }

            [Authorize(Policy = Products.Create)]
            [HttpGet] // Get Create Modal
            public async Task<IActionResult> CreateModal()
            {
            ViewBag.Categories = await _productService.GetCategoriesAsync();
                return PartialView("_CreateEditModal", new CreateEditProductDto());
            }

            [Authorize(Policy = Products.Create)]
            [AjaxOnly]
            [HttpPost] // Create New
            public async Task<OperationResult> Create(CreateEditProductDto input)
            {
                if (!ModelState.IsValid)
                    return OperationResult.Failure(GetModelErrors());

                return await _productService.CreateAsync(input);
            }

            [Authorize(Policy = Products.Edit)]
            [HttpGet] // Get Edit Modal
            public async Task<IActionResult> EditModal(int id)
            {
                var product = await _productService.GetByIdOrDefaultAsync(id);
                if (product == null || product.Id == 0)
                        return Json(OperationResult.NotFound());

                ViewBag.Categories = await _productService.GetCategoriesAsync();
                return PartialView("_CreateEditModal", product);
            }

            [Authorize(Policy = Products.Edit)]
            [AjaxOnly]
            [HttpPost] // Edit New
            public async Task<OperationResult> Edit(CreateEditProductDto input)
            {
                if (!ModelState.IsValid)
                    return OperationResult.Failure(GetModelErrors());

                return await _productService.UpdateAsync(input);
            }

            [Authorize(Policy = Products.Edit)]
            [AjaxOnly]
            [HttpPost] // Toggle Activation
            public async Task<OperationResult> ToggleActivation(int id)
            {
                return await _productService.ToggleActivationAsync(id);
            }

            [Authorize(Policy = Products.Delete)]
            [AjaxOnly]
            [HttpDelete] // delete action
            public async Task<OperationResult> Delete(int id)
            {
                return await _productService.DeleteAsync(id);
            }
        }
}
