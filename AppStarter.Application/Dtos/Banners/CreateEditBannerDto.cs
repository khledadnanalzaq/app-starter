using AppStarter.Application.Resources;
using System.ComponentModel.DataAnnotations;

namespace AppStarter.Application.Dtos.Banners
{
    public class CreateEditBannerDto
    {
        [Display(Name = nameof(Global.Id), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public int Id { get; set; }

        [Display(Name = nameof(Global.Title), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string Title { get; set; }

        [Display(Name = nameof(Global.Description), ResourceType = typeof(Global))]
        public string? Description { get; set; }

        [Display(Name = nameof(Global.BannerImage), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string BannerImage { get; set; }

        [Display(Name = nameof(Global.Link), ResourceType = typeof(Global))]
        public string? OptionalLink { get; set; }

        public bool IsActive { get; set; }
    }
}
