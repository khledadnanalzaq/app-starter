using AppStarter.Application.Resources;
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
        public string Name { get; set; }
        [Display(Name = nameof(Global.Description), ResourceType = typeof(Global))]
        public string Description { get; set; }
        public bool IsActive { get; set; }
    }
}
