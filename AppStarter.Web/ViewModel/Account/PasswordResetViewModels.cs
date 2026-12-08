using System.ComponentModel.DataAnnotations;
using AppStarter.Application.Resources;

namespace AppStarter.Web.ViewModel.Account
{
    public class ForgotPasswordViewModel
    {
        [Display(Name = nameof(Global.Email), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = nameof(Global.Required), ErrorMessageResourceType = typeof(Global))]
        [EmailAddress(ErrorMessageResourceName = nameof(Global.InvalidEmail), ErrorMessageResourceType = typeof(Global))]
        public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordViewModel
    {
        // Both come from the link in the email (hidden fields in the form).
        [Required]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Token { get; set; } = string.Empty;

        [Display(Name = nameof(Global.NewPassword), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = nameof(Global.Required), ErrorMessageResourceType = typeof(Global))]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;

        [Display(Name = nameof(Global.ConfirmPassword), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = nameof(Global.Required), ErrorMessageResourceType = typeof(Global))]
        [Compare(nameof(NewPassword), ErrorMessageResourceName = nameof(Global.ComparePassword), ErrorMessageResourceType = typeof(Global))]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
