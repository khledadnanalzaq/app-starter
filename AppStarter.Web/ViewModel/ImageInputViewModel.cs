using AppStarter.Domain.Enums;

namespace AppStarter.Web.ViewModel
{
    /// <summary>
    /// Settings for the shared image picker (Views/Shared/_ImageInput.cshtml), Metronic's "image input":
    /// pencil = change, x = cancel the new choice, x on an existing image = remove it.
    /// Usage in a form:
    ///   <partial name="_ImageInput" model='new ImageInputViewModel { Id = "userPhoto", FieldName = "ProfilePhotoPath",
    ///            CurrentPath = Model.ProfilePhotoPath, Target = ImageUploadTarget.UserProfilePhotos }' />
    /// and in the JS after the form is shown:  initImageInput("userPhoto");
    /// </summary>
    public class ImageInputViewModel
    {
        /// <summary>Unique id of the picker on the page.</summary>
        public string Id { get; set; } = "imageInput";

        /// <summary>The form field that receives the saved path (e.g. "ProfilePhotoPath").</summary>
        public string FieldName { get; set; } = string.Empty;

        /// <summary>The image already saved, or null.</summary>
        public string? CurrentPath { get; set; }

        /// <summary>Which upload folder (FilesController checks it).</summary>
        public ImageUploadTarget Target { get; set; }

        /// <summary>false for a required image (e.g. a banner): no remove button.</summary>
        public bool AllowRemove { get; set; } = true;

        /// <summary>Size of the preview box (Metronic classes).</summary>
        public string SizeClasses { get; set; } = "w-125px h-125px";

        /// <summary>What is shown when there is no image.</summary>
        public string EmptyImage { get; set; } = AppStarter.Domain.Constants.DefaultImages.UserAvatar;

        /// <summary>Extra CSS classes on the picker (e.g. "image-input-contain" so a wide empty image isn't cropped).</summary>
        public string ExtraClasses { get; set; } = string.Empty;
    }
}
