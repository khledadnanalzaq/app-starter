using AppStarter.Application.Resources;
using AppStarter.Domain.Constants;
using Microsoft.AspNetCore.Routing.Constraints;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace AppStarter.Application.Dtos.Category
{
    public class CreateEditCategoryDto
    {
        [Display(Name = nameof(Global.Id), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public int Id { get; set; }
        [Display(Name = nameof(Global.Name), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [StringLength(ApplicationConstant.MaxStringName, MinimumLength = ApplicationConstant.MinStringName)]
        public string Name { get; set; }
        [Display(Name = nameof(Global.Description), ResourceType = typeof(Global))]
        [StringLength(ApplicationConstant.MaxStringDescription,MinimumLength = ApplicationConstant.MinStringDescription)]
        public string? Description { get; set; }
        public bool IsActive { get; set; }

        [Display(Name = nameof(Global.DisplayOrder), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        //[Range(0 , 1000,ErrorMessageResourceType =typeof(Global),ErrorMessageResourceName ="DisplayOrderRange")]
        public int DisplayOrder { get; set; }
    }
}
