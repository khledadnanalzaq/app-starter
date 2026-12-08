using AppStarter.Application.Resources;
using AppStarter.Domain.Constants;
using AppStarter.Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace AppStarter.Application.Dtos.ApplicationUsers
{
    public class MyProfileDto
    {
        [Display(Name = nameof(Global.Name), ResourceType = typeof(Global))]
        [StringLength(ApplicationConstant.MaxStringName, MinimumLength = ApplicationConstant.MinStringName, ErrorMessageResourceName = "StringLengthValidation", ErrorMessageResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string FullName { get; set; }

        [Display(Name = nameof(Global.UserName), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [StringLength(ApplicationConstant.MaxStringName, MinimumLength = ApplicationConstant.MinStringName, ErrorMessageResourceName = "StringLengthValidation", ErrorMessageResourceType = typeof(Global))]
        public string UserName { get; set; }

        [Display(Name = nameof(Global.Gender), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public Gender Gender { get; set; }

        [Display(Name = nameof(Global.Image), ResourceType = typeof(Global))]
        public string? ProfilePhotoPath { get; set; }
    }
}
