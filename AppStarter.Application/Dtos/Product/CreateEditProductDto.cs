using AppStarter.Application.Resources;
using AppStarter.Domain.Constants;
using System.ComponentModel.DataAnnotations;

namespace AppStarter.Application.Dtos.Product
{
    public class CreateEditProductDto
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
        [Display(Name = nameof(Global.Price), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [Range( 0.01 , 9999999999999999)]
        public decimal Price { get; set; }
        [Display(Name = nameof(Global.StockQuantity), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [Range(0 , int.MaxValue)]
        public int StockQuantity { get; set; }
        [Display(Name = nameof(Global.CategoryName), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [Range(1, int.MaxValue)]
        public int CategoryId { get; set; }
        public bool IsActive { get; set; } = true;

        
        
    }
}
