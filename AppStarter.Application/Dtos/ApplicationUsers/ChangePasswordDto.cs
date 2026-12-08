using AppStarter.Application.Resources;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace AppStarter.Application.Dtos.ApplicationUsers
{
    public class ChangePasswordDto
    {
        [Display(Name = nameof(Global.CurrentPassword), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string CurrentPassword { get; set; }

        [Display(Name = nameof(Global.NewPassword), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string NewPassword { get; set; }

        [Display(Name = nameof(Global.ConfirmPassword), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [Compare("NewPassword", ErrorMessageResourceName = "ComparePassword", ErrorMessageResourceType = typeof(Global))]
        public string ConfirmPassword { get; set; }
    }
}
