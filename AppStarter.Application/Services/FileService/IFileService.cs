using Microsoft.AspNetCore.Http;

namespace AppStarter.Application.Services.FileService
{
    /// <summary>
    /// Saves and deletes uploaded files. The rest of the code never knows WHERE files live:
    /// today it is a folder on the server (LocalFileService); tomorrow it could be cloud storage,
    /// and only the registration in FileStorageExtensions would change.
    /// </summary>
    public interface IFileService
    {
        /// <summary>Saves the file in the given folder and returns its web path, e.g. "/uploads/banners/{guid}.jpg".</summary>
        Task<string> SaveFileAsync(IFormFile file, string folder);

        /// <summary>Deletes a file by its web path. Refuses (returns false) any path outside the uploads folder.</summary>
        bool DeleteFile(string? webPath);
    }
}
