using System.ComponentModel.DataAnnotations;
using AppStarter.Application.Resources;

namespace AppStarter.Application.Dtos.Auth
{
    /// <summary>Step 1: "I forgot my password". The identifier is an email ("ali@x.com") or a phone number ("+970591234567").</summary>
    public class ForgotPasswordDto
    {
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string Identifier { get; set; } = string.Empty;
    }

    /// <summary>Step 2: the 6-digit code we sent.</summary>
    public class VerifyCodeDto
    {
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string Identifier { get; set; } = string.Empty;

        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string Code { get; set; } = string.Empty;
    }

    /// <summary>The answer of step 2: a short-lived key that lets the app set a new password (step 3).</summary>
    public class ResetTokenDto
    {
        public string ResetToken { get; set; } = string.Empty;
    }

    /// <summary>Step 3: the new password.</summary>
    public class ResetPasswordDto
    {
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string Identifier { get; set; } = string.Empty;

        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string ResetToken { get; set; } = string.Empty;

        [Display(Name = nameof(Global.NewPassword), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string NewPassword { get; set; } = string.Empty;
    }
}
