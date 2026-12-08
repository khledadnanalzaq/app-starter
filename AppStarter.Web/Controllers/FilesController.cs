using AppStarter.Application.Common;
using AppStarter.Application.Services.FileService;
using AppStarter.Domain.Constants;
using AppStarter.Domain.Enums;
using AppStarter.Web.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AppStarter.Web.Controllers
{
    /// <summary>
    /// The one upload endpoint of the admin panel (used by uploadImage() in General.js).
    /// The browser uploads the image first and gets back its path; the form then saves that path.
    /// </summary>
    [Authorize(Policy = AreaPolicies.AdminArea)]
    public class FilesController : ControllerBase
    {
        private readonly IFileService _fileService;
        private readonly ILogger<FilesController> _logger;

        // Each upload target has exactly one folder. Nothing else can be written to.
        private static readonly Dictionary<ImageUploadTarget, string> ImageFolderMap = new()
        {
            { ImageUploadTarget.UserProfilePhotos, UploadPaths.UserProfilePhotosFolder },
            { ImageUploadTarget.Banners, UploadPaths.BannersFolder }
        };

        public FilesController(IFileService fileService, ILogger<FilesController> logger)
        {
            _fileService = fileService;
            _logger = logger;
        }

        [HttpPost]
        [AjaxOnly]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(ImageFileValidator.MaxSizeInBytes + 64 * 1024)]
        public async Task<IActionResult> UploadImage(
            [FromForm] ImageUploadTarget target,
            [FromForm] IFormFile? file)
        {
            if (file == null)
                return BadRequest(new { success = false, message = "Please choose a file." });

            if (!ImageFolderMap.TryGetValue(target, out var folder))
                return BadRequest(new { success = false, message = "Invalid upload target." });

            // Extension + size + the real content of the file (magic bytes).
            await using (var stream = file.OpenReadStream())
            {
                var error = ImageFileValidator.Validate(file.FileName, file.Length, stream);
                if (error != null)
                    return BadRequest(new { success = false, message = error });
            }

            var relativePath = await _fileService.SaveFileAsync(file, folder);

            // The OLD file is not deleted here: the user may still cancel the form. The service deletes it
            // when the form is saved with a different image (see BannersService / ApplicationUsersService).
            return Ok(new { success = true, relativePath });
        }
    }
}
