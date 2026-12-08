namespace AppStarter.Domain.Enums
{
    // The only places an image can be uploaded to. A new upload screen adds a value here
    // and its folder in FilesController (and a folder constant in UploadPaths).
    public enum ImageUploadTarget
    {
        UserProfilePhotos = 0,
        Banners = 1
    }
}
