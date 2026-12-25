using AppStarter.Application.Resources;
using AppStarter.Domain.Constants;
using System.ComponentModel.DataAnnotations;

namespace AppStarter.Application.Dtos.Category
{
    public class CreateEditCategoryDto
    {
        [Display(Name = nameof(Global.Id), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public int Id { get; set; }
        [Display(Name = nameof(Global.Name), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [StringLength(ApplicationConstant.MaxStringName,MinimumLength = ApplicationConstant.MinStringName , ErrorMessageResourceName ="StringLengthValidation",ErrorMessageResourceType =typeof(Global))]
        public string Name { get; set; }
        [Display(Name = nameof(Global.Description), ResourceType = typeof(Global))]
        [StringLength(ApplicationConstant.MaxStringDescription, ErrorMessageResourceName = "StringLengthValidation", ErrorMessageResourceType = typeof(Global))]
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;

        [Display(Name = nameof(Global.DisplayOrder), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [Range(0 , 1000,ErrorMessageResourceType =typeof(Global),ErrorMessageResourceName = "DisplayOrderError")]
        public int? DisplayOrder { get; set; }
        
    }
}
