using AppStarter.Api.Common;
using AppStarter.Api.Models;
using AppStarter.Application.Common;
using AppStarter.Application.Dtos.Banners;
using AppStarter.Application.Dtos.Category;
using AppStarter.Application.Dtos.Common.Pagination;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.Banners;
using AppStarter.Application.Services.Categories;
using AppStarter.Application.Services.FileService;
using AppStarter.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static AppStarter.Domain.Constants.PermissionNames;

namespace AppStarter.Api.Controllers
{
    /// <summary>
    /// The REST example: "banners" is the thing, the verb says what to do, the status code says how it went.
    ///   GET    /api/banners            200  list, with search, sorting and pages      (everyone)
    ///   GET    /api/banners/{id}       200 / 404                                      (everyone)
    ///   POST   /api/banners            201 + Location header                          (permission Banners.Create)
    ///   PUT    /api/banners/{id}       200 / 404                                      (permission Banners.Edit)
    ///   PATCH  /api/banners/{id}/status 200 / 404                                     (permission Banners.Edit)
    ///   DELETE /api/banners/{id}       204 / 404                                      (permission Banners.Delete)
    ///   POST   /api/banners/image      200  upload the picture first, then use its path
    /// The permissions are the same ones the admin panel uses (set in Users Permissions).
    /// </summary>
    [Route("api/categories")]
    public class CategoriesController : BaseApiController
    {
        private readonly ICategoryService _categoryService;
        private readonly IAuthorizationService _authorization;

        public CategoriesController(ICategoryService categoryService, IFileService fileService, IAuthorizationService authorization)
        {
            _categoryService = categoryService;
            _authorization = authorization;
        }

        // ------------------------------------------------------------------ GET list
        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<PagedResponse<CategoryResponse>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll([FromQuery] CategoryQuery query)
        {
            if (query.Sort != null && !CategoryQuery.SortableColumns.Contains(query.Sort, StringComparer.OrdinalIgnoreCase))
                return BadRequest(ApiResponse.Fail($"sort must be one of: {string.Join(", ", CategoryQuery.SortableColumns)}."));

            if (query.Dir != null && !new[] { "asc", "desc" }.Contains(query.Dir, StringComparer.OrdinalIgnoreCase))
                return BadRequest(ApiResponse.Fail("dir must be asc or desc."));

            // Visitors see only the active banners. Staff may ask for all of them.
            if (query.IncludeInactive && !await CanAsync(Banners.View))
                return Forbidden();

            var page = await _categoryService.GetAllAsync(new PagedResultRequestDto<CategoryDto>
            {
                SearchValue = new CategoryDto { Keyword = query.Search, IsActive = query.IncludeInactive ? null : true },
                SortColumn = query.Sort ?? "dateCreated",
                SortColumnDirection = query.Dir ?? "asc",
                Skip = (query.Page - 1) * query.PageSize,
                PageSize = query.PageSize,
            });

            return Ok(ApiResponse.Ok(new PagedResponse<CategoryResponse>
            {
                Items = page.Data.Select(b => ToResponse(b.Id, b.Name, b.Description,b.IsActive ?? false)).ToList(),
                TotalCount = page.TotalCount,
                Page = query.Page,
                PageSize = query.PageSize,
            }));
        }

        // ------------------------------------------------------------------ GET one
        [HttpGet("{id:int}", Name = "GetCategory")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<CategoryResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetById(int id)
        {
            var category = await GetCategoryAsync(id);

            // An inactive banner doesn't exist for visitors (404, not 403: we don't confirm that it exists).
            if (category == null || (!category.IsActive && !await CanAsync(Banners.View)))
                return Error(OperationStatus.NotFound, Global.NotFound);

            return Ok(ApiResponse.Ok(category));
        }

        // ------------------------------------------------------------------ POST (create)
        [HttpPost]
        //[Authorize(Policy = Categories.Create)]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<CategoryResponse>), StatusCodes.Status201Created)]
        public async Task<IActionResult> Create(CategoryRequest input)
        {
            var result = await _categoryService.CreateAsync(ToDto(0, input));
            if (!result.Success)
                return Error(result.Status, result.Message);

            var created = await GetCategoryAsync(result.ReturnId);

            // 201 Created + a Location header with the address of the new banner.
            return CreatedAtRoute("GetCategory", new { id = result.ReturnId }, ApiResponse.Ok(created!));
        }

        // ------------------------------------------------------------------ PUT (replace)
        [HttpPut("{id:int}")]
        [Authorize(Policy = Categories.Edit)]
        [ProducesResponseType(typeof(ApiResponse<CategoryResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Update(int id, CategoryRequest input)
        {
            var result = await _categoryService.UpdateAsync(ToDto(id, input));
            if (!result.Success)
                return Error(result.Status, result.Message);

            return Ok(ApiResponse.Ok((await GetCategoryAsync(id))!));
        }

        // ------------------------------------------------------------------ PATCH (change one thing)
        [HttpPatch("{id:int}/status")]
        [Authorize(Policy = Categories.Edit)]
        [ProducesResponseType(typeof(ApiResponse<CategoryResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> SetStatus(int id, CategoryStatusRequest input)
        {
            var category = await GetCategoryAsync(id);
            if (category == null)
                return Error(OperationStatus.NotFound, Global.NotFound);

            if (category.IsActive != input.IsActive)
            {
                var result = await _categoryService.ToggleActivationAsync(id);
                if (!result.Success)
                    return Error(result.Status, result.Message);
            }

            return Ok(ApiResponse.Ok((await GetCategoryAsync(id))!));
        }

        // ------------------------------------------------------------------ DELETE
        [HttpDelete("{id:int}")]
        [Authorize(Policy = Categories.Delete)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _categoryService.DeleteAsync(id);
            return result.Success ? NoContent() : Error(result.Status, result.Message); // 204: done, nothing to send back
        }

        // ------------------------------------------------------------------ picture upload
        /// <summary>Upload the banner picture (multipart/form-data, field "file"). Use the returned path in POST/PUT.</summary>

        // ================================================================== helpers

        private async Task<bool> CanAsync(string permission)
            => User.Identity?.IsAuthenticated == true && (await _authorization.AuthorizeAsync(User, permission)).Succeeded;

        private IActionResult Forbidden()
            => StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(Global.Forbidden));

        private string AbsoluteUrl(string path) => $"{Request.Scheme}://{Request.Host}{path}";

        private CategoryResponse ToResponse(int id, string name, string? description, bool isActive) => new()
        {
            Id = id,
            Name = name,
            Description = description,
            IsActive = isActive,
        };

        private async Task<CategoryResponse?> GetCategoryAsync(int id)
        {
            var category = await _categoryService.GetByIdOrDefaultAsync(id);
            return category.Id == 0
                ? null
                : ToResponse(category.Id, category.Name, category.Description, category.IsActive);
        }

        private static CreateEditCategoryDto ToDto(int id, CategoryRequest input) => new()
        {
            Id = id,
            Name = input.Name.Trim(),
            Description = input.Description?.Trim(),
            IsActive = input.IsActive,
        };
    }
}
