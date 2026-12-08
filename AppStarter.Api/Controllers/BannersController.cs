using AppStarter.Api.Common;
using AppStarter.Api.Models;
using AppStarter.Application.Common;
using AppStarter.Application.Dtos.Banners;
using AppStarter.Application.Dtos.Common.Pagination;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.Banners;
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
    [Route("api/banners")]
    public class BannersController : BaseApiController
    {
        private readonly IBannersService _bannersService;
        private readonly IFileService _fileService;
        private readonly IAuthorizationService _authorization;

        public BannersController(IBannersService bannersService, IFileService fileService, IAuthorizationService authorization)
        {
            _bannersService = bannersService;
            _fileService = fileService;
            _authorization = authorization;
        }

        // ------------------------------------------------------------------ GET list
        [HttpGet]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<PagedResponse<BannerResponse>>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll([FromQuery] BannersQuery query)
        {
            if (query.Sort != null && !BannersQuery.SortableColumns.Contains(query.Sort, StringComparer.OrdinalIgnoreCase))
                return BadRequest(ApiResponse.Fail($"sort must be one of: {string.Join(", ", BannersQuery.SortableColumns)}."));

            if (query.Dir != null && !new[] { "asc", "desc" }.Contains(query.Dir, StringComparer.OrdinalIgnoreCase))
                return BadRequest(ApiResponse.Fail("dir must be asc or desc."));

            // Visitors see only the active banners. Staff may ask for all of them.
            if (query.IncludeInactive && !await CanAsync(Banners.View))
                return Forbidden();

            var page = await _bannersService.GetAllAsync(new PagedResultRequestDto<BannerDto>
            {
                SearchValue = new BannerDto { Keyword = query.Search, IsActive = query.IncludeInactive ? null : true },
                SortColumn = query.Sort ?? "dateCreated",
                SortColumnDirection = query.Dir ?? "asc",
                Skip = (query.Page - 1) * query.PageSize,
                PageSize = query.PageSize,
            });

            return Ok(ApiResponse.Ok(new PagedResponse<BannerResponse>
            {
                Items = page.Data.Select(b => ToResponse(b.Id, b.Title, b.Description, b.BannerImage, b.OptionalLink, b.IsActive ?? false)).ToList(),
                TotalCount = page.TotalCount,
                Page = query.Page,
                PageSize = query.PageSize,
            }));
        }

        // ------------------------------------------------------------------ GET one
        [HttpGet("{id:int}", Name = "GetBanner")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<BannerResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetById(int id)
        {
            var banner = await GetBannerAsync(id);

            // An inactive banner doesn't exist for visitors (404, not 403: we don't confirm that it exists).
            if (banner == null || (!banner.IsActive && !await CanAsync(Banners.View)))
                return Error(OperationStatus.NotFound, Global.NotFound);

            return Ok(ApiResponse.Ok(banner));
        }

        // ------------------------------------------------------------------ POST (create)
        [HttpPost]
        [Authorize(Policy = Banners.Create)]
        [ProducesResponseType(typeof(ApiResponse<BannerResponse>), StatusCodes.Status201Created)]
        public async Task<IActionResult> Create(BannerRequest input)
        {
            var result = await _bannersService.CreateAsync(ToDto(0, input));
            if (!result.Success)
                return Error(result.Status, result.Message);

            var created = await GetBannerAsync(result.ReturnId);

            // 201 Created + a Location header with the address of the new banner.
            return CreatedAtRoute("GetBanner", new { id = result.ReturnId }, ApiResponse.Ok(created!));
        }

        // ------------------------------------------------------------------ PUT (replace)
        [HttpPut("{id:int}")]
        [Authorize(Policy = Banners.Edit)]
        [ProducesResponseType(typeof(ApiResponse<BannerResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Update(int id, BannerRequest input)
        {
            var result = await _bannersService.UpdateAsync(ToDto(id, input));
            if (!result.Success)
                return Error(result.Status, result.Message);

            return Ok(ApiResponse.Ok((await GetBannerAsync(id))!));
        }

        // ------------------------------------------------------------------ PATCH (change one thing)
        [HttpPatch("{id:int}/status")]
        [Authorize(Policy = Banners.Edit)]
        [ProducesResponseType(typeof(ApiResponse<BannerResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> SetStatus(int id, BannerStatusRequest input)
        {
            var banner = await GetBannerAsync(id);
            if (banner == null)
                return Error(OperationStatus.NotFound, Global.NotFound);

            if (banner.IsActive != input.IsActive)
            {
                var result = await _bannersService.ToggleActivationAsync(id);
                if (!result.Success)
                    return Error(result.Status, result.Message);
            }

            return Ok(ApiResponse.Ok((await GetBannerAsync(id))!));
        }

        // ------------------------------------------------------------------ DELETE
        [HttpDelete("{id:int}")]
        [Authorize(Policy = Banners.Delete)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _bannersService.DeleteAsync(id);
            return result.Success ? NoContent() : Error(result.Status, result.Message); // 204: done, nothing to send back
        }

        // ------------------------------------------------------------------ picture upload
        /// <summary>Upload the banner picture (multipart/form-data, field "file"). Use the returned path in POST/PUT.</summary>
        [HttpPost("image")]
        [Authorize]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(ImageFileValidator.MaxSizeInBytes + 64 * 1024)]
        [ProducesResponseType(typeof(ApiResponse<ImageUploadResponse>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UploadImage(IFormFile file)
        {
            if (!await CanAsync(Banners.Create) && !await CanAsync(Banners.Edit))
                return Forbidden();

            // Extension + size + the real content of the file (magic bytes).
            await using (var stream = file.OpenReadStream())
            {
                var error = ImageFileValidator.Validate(file.FileName, file.Length, stream);
                if (error != null)
                    return BadRequest(ApiResponse.Fail(error));
            }

            var path = await _fileService.SaveFileAsync(file, UploadPaths.BannersFolder);
            return Ok(ApiResponse.Ok(new ImageUploadResponse { Path = path, Url = AbsoluteUrl(path) }));
        }

        // ================================================================== helpers

        private async Task<bool> CanAsync(string permission)
            => User.Identity?.IsAuthenticated == true && (await _authorization.AuthorizeAsync(User, permission)).Succeeded;

        private IActionResult Forbidden()
            => StatusCode(StatusCodes.Status403Forbidden, ApiResponse.Fail(Global.Forbidden));

        private string AbsoluteUrl(string path) => $"{Request.Scheme}://{Request.Host}{path}";

        private BannerResponse ToResponse(int id, string title, string? description, string image, string? link, bool isActive) => new()
        {
            Id = id,
            Title = title,
            Description = description,
            ImagePath = image,
            ImageUrl = AbsoluteUrl(image),
            Link = link,
            IsActive = isActive,
        };

        private async Task<BannerResponse?> GetBannerAsync(int id)
        {
            var banner = await _bannersService.GetByIdOrDefaultAsync(id);
            return banner.Id == 0
                ? null
                : ToResponse(banner.Id, banner.Title, banner.Description, banner.BannerImage, banner.OptionalLink, banner.IsActive);
        }

        private static CreateEditBannerDto ToDto(int id, BannerRequest input) => new()
        {
            Id = id,
            Title = input.Title.Trim(),
            Description = input.Description?.Trim(),
            BannerImage = input.ImagePath,
            OptionalLink = input.Link,
            IsActive = input.IsActive,
        };
    }
}
