namespace AppStarter.Application.Common
{
    /// <summary>
    /// Checks an uploaded image before we save it. Pure logic (no disk, no database), so it is easy to unit-test.
    /// The extension alone proves nothing: anyone can rename "virus.exe" to "photo.jpg".
    /// So we also read the first bytes of the file ("magic bytes"), which every real image format starts with.
    /// </summary>
    public static class ImageFileValidator
    {
        public const long MaxSizeInBytes = 5 * 1024 * 1024; // 5 MB

        private static readonly Dictionary<string, byte[]> Signatures = new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = [0xFF, 0xD8, 0xFF],
            [".jpeg"] = [0xFF, 0xD8, 0xFF],
            [".png"] = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A],
            [".gif"] = [0x47, 0x49, 0x46, 0x38],   // GIF8
            [".webp"] = [0x52, 0x49, 0x46, 0x46],  // RIFF, then WEBP at byte 8 (checked below)
        };

        private static readonly byte[] WebpMarker = [0x57, 0x45, 0x42, 0x50]; // WEBP

        public static IReadOnlyCollection<string> AllowedExtensions => Signatures.Keys;

        /// <summary>Returns null when the file is a valid image, otherwise the reason it was refused.</summary>
        public static string? Validate(string fileName, long length, Stream content)
        {
            if (length == 0)
                return "The file is empty.";

            if (length > MaxSizeInBytes)
                return $"The file is larger than {MaxSizeInBytes / 1024 / 1024} MB.";

            var extension = Path.GetExtension(fileName);
            if (string.IsNullOrEmpty(extension) || !Signatures.TryGetValue(extension, out var signature))
                return "Only JPG, PNG, GIF and WEBP images are allowed.";

            var header = new byte[12];
            var read = content.Read(header, 0, header.Length);
            if (content.CanSeek)
                content.Position = 0;

            var matches = read >= signature.Length && header.AsSpan(0, signature.Length).SequenceEqual(signature);

            if (matches && extension.Equals(".webp", StringComparison.OrdinalIgnoreCase))
                matches = read >= 12 && header.AsSpan(8, 4).SequenceEqual(WebpMarker);

            return matches ? null : "The file content is not a real image.";
        }
    }
}
