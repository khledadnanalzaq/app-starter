using AppStarter.Application.Resources;
using AppStarter.Domain.Constants;
using AppStarter.Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace AppStarter.Application.Dtos.ApplicationUsers
{
    public class CreateEditApplicationUserDto
    {
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public int Id { get; set; }

        [Display(Name = nameof(Global.Name), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [StringLength(ApplicationConstant.MaxStringName, MinimumLength = ApplicationConstant.MinStringName, ErrorMessageResourceName = "StringLengthValidation", ErrorMessageResourceType = typeof(Global))]
        public string FullName { get; set; }

        [Display(Name = nameof(Global.UserName), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [StringLength(ApplicationConstant.MaxStringName, MinimumLength = ApplicationConstant.MinStringName, ErrorMessageResourceName = "StringLengthValidation", ErrorMessageResourceType = typeof(Global))]
        public string UserName { get; set; }

        [Display(Name = nameof(Global.UserRole), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public int? RoleId { get; set; }

        [Display(Name = nameof(Global.Gender), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public Gender? Gender { get; set; }

        [Display(Name = nameof(Global.Image), ResourceType = typeof(Global))]
        public string? ProfilePhotoPath { get; set; }
        public bool IsActive { get; set; }


        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string? Password { get; set; }

        [Display(Name = nameof(Global.ConfirmPassword), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [Compare("Password", ErrorMessageResourceName = "ComparePassword", ErrorMessageResourceType = typeof(Global))]
        public string? ConfirmPassword { get; set; }
    }
}
