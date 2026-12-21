using System.ComponentModel.DataAnnotations;
using AppStarter.Application.Resources;
using AppStarter.Domain.Constants;

namespace AppStarter.Api.Models
{
    /// <summary>GET /api/banners?page=1&amp;pageSize=10&amp;search=sale&amp;sort=title&amp;dir=asc</summary>
    public class CategoryQuery
    {
        public static readonly string[] SortableColumns = ["name", "description", "dateCreated", "isActive"];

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
    public class CategoryRequest
    {
        [Display(Name = nameof(Global.Name), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [StringLength(ApplicationConstant.MaxStringName, ErrorMessageResourceName = "StringLengthValidation", ErrorMessageResourceType = typeof(Global))]
        public string Name { get; set; } = string.Empty;

        [StringLength(ApplicationConstant.MaxStringDescription)]
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CategoryStatusRequest
    {
        public bool IsActive { get; set; }
    }

    public class CategoryResponse
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }  
        public bool IsActive { get; set; }
    }
}
