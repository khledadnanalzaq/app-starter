using System.Text.RegularExpressions;

namespace AppStarter.Domain.Constants
{
    /// <summary>
    /// The upload folders, and the one check every stored file path must pass before we trust it.
    /// A stored path always looks like "/uploads/{folder}/{fileName}".
    /// </summary>
    public static class UploadPaths
    {
        public const string RequestPath = "/uploads";

        public const string UserProfilePhotosFolder = "user_profile_photos";
        public const string BannersFolder = "banners";

        // We name every file "{guid}{ext}", so a real file name is only letters, digits, '.', '_' and '-'.
        // \z (not $): "$" would also accept a trailing new line.
        private static readonly Regex FileNamePattern =
            new(@"\A[A-Za-z0-9._-]+\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>
        /// True only for "/uploads/{folder}/{fileName}": directly inside that folder, with a plain file name.
        /// No "..", no backslash, no extra sub-folder, nothing rooted. Use it on any path that came from the browser.
        /// </summary>
        public static bool IsInFolder(string? path, string folder)
        {
            var prefix = $"{RequestPath}/{folder}/";

            if (string.IsNullOrEmpty(path) || !path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;

            var fileName = path.Substring(prefix.Length);

            return fileName.Length > 0
                && !fileName.Contains("..")
                && FileNamePattern.IsMatch(fileName);
        }

        public static bool IsEmptyOrInFolder(string? path, string folder)
            => string.IsNullOrEmpty(path) || IsInFolder(path, folder);
    }
}
