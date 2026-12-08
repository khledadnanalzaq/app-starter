using System.ComponentModel.DataAnnotations;
using AppStarter.Application.Resources;
using AppStarter.Domain.Constants;

namespace AppStarter.Api.Models
{
    /// <summary>GET /api/banners?page=1&amp;pageSize=10&amp;search=sale&amp;sort=title&amp;dir=asc</summary>
    public class BannersQuery
    {
        public static readonly string[] SortableColumns = ["title", "description", "dateCreated", "isActive"];

        [Range(1, int.MaxValue)]
        public int Page { get; set; } = 1;

        [Range(1, 50)]
        public int PageSize { get; set; } = 10;

        public string? Search { get; set; }

        /// <summary>title, description, dateCreated or isActive (default: dateCreated).</summary>
        public string? Sort { get; set; }

        /// <summary>asc or desc (default: asc).</summary>
        public string? Dir { get; set; }

        /// <summary>Staff with the Banners.View permission can also list the inactive banners.</summary>
        public bool IncludeInactive { get; set; }
    }

    /// <summary>The body of POST /api/banners and PUT /api/banners/{id}.</summary>
    public class BannerRequest
    {
        [Display(Name = nameof(Global.Title), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [StringLength(ApplicationConstant.MaxStringName, ErrorMessageResourceName = "StringLengthValidation", ErrorMessageResourceType = typeof(Global))]
        public string Title { get; set; } = string.Empty;

        [StringLength(ApplicationConstant.MaxStringDescription)]
        public string? Description { get; set; }

        /// <summary>The path returned by POST /api/banners/image (e.g. "/uploads/banners/abc.png").</summary>
        [Display(Name = nameof(Global.BannerImage), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string ImagePath { get; set; } = string.Empty;

        [Url]
        public string? Link { get; set; }

        public bool IsActive { get; set; } = true;
    }

    public class BannerStatusRequest
    {
        public bool IsActive { get; set; }
    }

    public class BannerResponse
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string ImagePath { get; set; } = string.Empty;

        /// <summary>The full address of the picture, ready for an &lt;img&gt; or an app.</summary>
        public string ImageUrl { get; set; } = string.Empty;

        public string? Link { get; set; }
        public bool IsActive { get; set; }
    }

    public class ImageUploadResponse
    {
        public string Path { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
    }
}
