using AppStarter.Application.Services.FileService;
using AppStarter.Domain.Constants;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;

namespace AppStarter.Infrastructure.Storage
{
    /// <summary>
    /// "FileStorage" section in appsettings.json.
    /// RootPath is a folder OUTSIDE the web projects, so the admin panel and the API share the same files
    /// and a new deployment never deletes them. Leave it empty in development: the "uploads" folder in the
    /// solution folder is used. On a server set a full path, e.g. "D:\\AppData\\Uploads".
    /// </summary>
    public class FileStorageOptions
    {
        public const string SectionName = "FileStorage";

        public string? RootPath { get; set; }
    }

    /// <summary>The resolved full path of the uploads folder (registered once at start-up).</summary>
    public sealed record UploadsRoot(string Path);

    /// <summary>Stores uploaded files in a folder on the server.</summary>
    public class LocalFileService : IFileService
    {
        private readonly string _rootPath;
        private readonly ILogger<LocalFileService> _logger;

        public LocalFileService(UploadsRoot uploadsRoot, ILogger<LocalFileService> logger)
        {
            _rootPath = uploadsRoot.Path;
            _logger = logger;
        }

        public async Task<string> SaveFileAsync(IFormFile file, string folder)
        {
            var folderPath = Path.Combine(_rootPath, folder);
            Directory.CreateDirectory(folderPath);

            // Never use the name the user sent: a random name can't be guessed and can't overwrite anything.
            var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(file.FileName).ToLowerInvariant()}";

            await using (var stream = new FileStream(Path.Combine(folderPath, fileName), FileMode.CreateNew))
            {
                await file.CopyToAsync(stream);
            }

            return $"{UploadPaths.RequestPath}/{folder}/{fileName}";
        }

        // The path often comes back from the browser (a hidden form field), so it is never trusted:
        // only a file that really sits inside the uploads folder can be deleted.
        public bool DeleteFile(string? webPath)
        {
            var fullPath = ResolveFullPath(webPath);
            if (fullPath == null)
            {
                _logger.LogWarning("Refused to delete a file outside the uploads folder: {WebPath}", webPath);
                return false;
            }

            if (!File.Exists(fullPath))
                return false;

            File.Delete(fullPath);
            return true;
        }

        // "/uploads/banners/x.jpg" -> "<root>\banners\x.jpg", or null when it points anywhere else.
        private string? ResolveFullPath(string? webPath)
        {
            var prefix = UploadPaths.RequestPath + "/";

            if (string.IsNullOrWhiteSpace(webPath)
                || !webPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                || webPath.Contains('\\')
                || webPath.Contains(".."))
                return null;

            try
            {
                var root = Path.GetFullPath(_rootPath) + Path.DirectorySeparatorChar;
                var relative = webPath.Substring(prefix.Length).Replace('/', Path.DirectorySeparatorChar);
                var fullPath = Path.GetFullPath(Path.Combine(root, relative));

                var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
                return fullPath.StartsWith(root, comparison) ? fullPath : null;
            }
            catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
            {
                return null;
            }
        }
    }

    public static class FileStorageExtensions
    {
        public static IServiceCollection AddFileStorage(this IServiceCollection services,
            IConfiguration configuration, IWebHostEnvironment environment)
        {
            var options = configuration.GetSection(FileStorageOptions.SectionName).Get<FileStorageOptions>() ?? new();

            // Empty (development): "<solution folder>/uploads", shared by AppStarter.Web and AppStarter.Api.
            var rootPath = string.IsNullOrWhiteSpace(options.RootPath)
                ? Path.Combine(environment.ContentRootPath, "..", "uploads")
                : options.RootPath;

            rootPath = Path.GetFullPath(rootPath);
            Directory.CreateDirectory(rootPath);

            services.AddSingleton(new UploadsRoot(rootPath));
            services.AddScoped<IFileService, LocalFileService>();
            return services;
        }

        /// <summary>
        /// Serves the uploads folder at "/uploads". Read only: a file is reachable by its exact name only,
        /// there is no folder listing, "../" can't leave the folder, and only known file types are served.
        /// </summary>
        public static IApplicationBuilder UseUploadedFiles(this IApplicationBuilder app)
        {
            var root = app.ApplicationServices.GetRequiredService<UploadsRoot>();

            return app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = new PhysicalFileProvider(root.Path),
                RequestPath = UploadPaths.RequestPath,
                ServeUnknownFileTypes = false,
                OnPrepareResponse = ctx => ctx.Context.Response.Headers["X-Content-Type-Options"] = "nosniff"
            });
        }
    }
}
