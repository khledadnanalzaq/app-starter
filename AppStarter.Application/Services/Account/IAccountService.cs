using System.ComponentModel.DataAnnotations;
using AppStarter.Application.Dtos.Auth;
using AppStarter.Application.Resources;
using AppStarter.Domain.Constants;
using AppStarter.Domain.Enums;
using Microsoft.AspNetCore.Http;

namespace AppStarter.Application.Services.Account
{
    public class UpdateMyAccountDto
    {
        [Display(Name = nameof(Global.Name), ResourceType = typeof(Global))]
        [Required(ErrorMessageResourceName = "Required", ErrorMessageResourceType = typeof(Global))]
        [StringLength(ApplicationConstant.MaxStringName, MinimumLength = ApplicationConstant.MinStringName, ErrorMessageResourceName = "StringLengthValidation", ErrorMessageResourceType = typeof(Global))]
        public string FullName { get; set; } = string.Empty;

        public Gender? Gender { get; set; }

        /// <summary>Leave empty to remove the phone number.</summary>
        public string? PhoneNumber { get; set; }
    }

    /// <summary>"My account" for the signed-in user of the API. The id always comes from the token, never from the request.</summary>
    public interface IAccountService
    {
        Task<OperationResult<UserInfoDto>> GetMeAsync(int userId);

        Task<OperationResult<UserInfoDto>> UpdateMeAsync(int userId, UpdateMyAccountDto input);

        /// <summary>Checks the picture (type, size, real content), saves it and deletes the old one.</summary>
        Task<OperationResult<UserInfoDto>> UpdatePhotoAsync(int userId, IFormFile file);

        Task<OperationResult<UserInfoDto>> DeletePhotoAsync(int userId);
    }
}
