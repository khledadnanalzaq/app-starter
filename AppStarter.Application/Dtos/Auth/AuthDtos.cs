using System.ComponentModel.DataAnnotations;
using AppStarter.Application.Resources;
using AppStarter.Domain.Constants;
using AppStarter.Domain.Enums;

namespace AppStarter.Application.Dtos.Auth
{
    public class RegisterDto
    {
        [Display(Name = nameof(Global.Name), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [StringLength(ApplicationConstant.MaxStringName, MinimumLength = ApplicationConstant.MinStringName, ErrorMessageResourceName = "StringLengthValidation", ErrorMessageResourceType = typeof(Global))]
        public string FullName { get; set; } = string.Empty;

        [Display(Name = nameof(Global.Email), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [EmailAddress(ErrorMessageResourceName = "InvalidEmail", ErrorMessageResourceType = typeof(Global))]
        public string Email { get; set; } = string.Empty;

        [Display(Name = nameof(Global.Password), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string Password { get; set; } = string.Empty;

        /// <summary>Optional. Needed to receive a password reset code by SMS.</summary>
        public string? PhoneNumber { get; set; }

        public Gender? Gender { get; set; }
    }

    public class LoginDto
    {
        /// <summary>The email (or user name) of the account.</summary>
        [Display(Name = nameof(Global.UserName), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string UserName { get; set; } = string.Empty;

        [Display(Name = nameof(Global.Password), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string Password { get; set; } = string.Empty;
    }

    public class RefreshTokenDto
    {
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string RefreshToken { get; set; } = string.Empty;
    }

    public class ChangeMyPasswordDto
    {
        [Display(Name = nameof(Global.CurrentPassword), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string CurrentPassword { get; set; } = string.Empty;

        [Display(Name = nameof(Global.NewPassword), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        public string NewPassword { get; set; } = string.Empty;
    }

    /// <summary>What the app gets after sign in, register, refresh or change password.</summary>
    public class AuthResponseDto
    {
        public string AccessToken { get; set; } = string.Empty;
        public DateTime AccessTokenExpiresAtUtc { get; set; }

        public string RefreshToken { get; set; } = string.Empty;
        public DateTime RefreshTokenExpiresAtUtc { get; set; }

        public UserInfoDto User { get; set; } = new();
    }

    public class UserInfoDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public Gender? Gender { get; set; }
        public string? ProfilePhotoPath { get; set; }
        public List<string> Roles { get; set; } = [];
    }

    /// <summary>Who is calling: the IP address and the device (User-Agent). Saved with the refresh token.</summary>
    public record ClientInfo(string? IpAddress, string? DeviceInfo);
}
