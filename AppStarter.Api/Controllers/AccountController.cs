using AppStarter.Api.Common;
using AppStarter.Application.Common;
using AppStarter.Application.Dtos.Auth;
using AppStarter.Application.Services.Account;
using AppStarter.Application.Services.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AppStarter.Api.Controllers
{
    /// <summary>
    /// The signed-in user's own account. "me" always means the user in the token, so nobody can read or change
    /// another user's account by changing an id (the id is never taken from the request).
    ///   GET /api/account/me   PUT /api/account/me   PUT|DELETE /api/account/me/photo   PUT /api/account/password
    /// </summary>
    [Route("api/account")]
    [Authorize]
    public class AccountController : BaseApiController
    {
        private readonly IAuthService _authService;
        private readonly IAccountService _accountService;

        public AccountController(IAuthService authService, IAccountService accountService)
        {
            _authService = authService;
            _accountService = accountService;
        }

        /// <summary>My account.</summary>
        [HttpGet("me")]
        [ProducesResponseType(typeof(ApiResponse<UserInfoDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetMe()
            => ToResponse(await _accountService.GetMeAsync(CurrentUserId));

        /// <summary>Change my name, gender and phone number.</summary>
        [HttpPut("me")]
        [ProducesResponseType(typeof(ApiResponse<UserInfoDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdateMe(UpdateMyAccountDto input)
            => ToResponse(await _accountService.UpdateMeAsync(CurrentUserId, input));

        /// <summary>Replace my picture (multipart/form-data, field "file": png, jpg, gif or webp, up to 5 MB).</summary>
        [HttpPut("me/photo")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(ImageFileValidator.MaxSizeInBytes + 64 * 1024)]
        [ProducesResponseType(typeof(ApiResponse<UserInfoDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> UpdatePhoto(IFormFile file)
            => ToResponse(await _accountService.UpdatePhotoAsync(CurrentUserId, file));

        /// <summary>Remove my picture.</summary>
        [HttpDelete("me/photo")]
        [ProducesResponseType(typeof(ApiResponse<UserInfoDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> DeletePhoto()
            => ToResponse(await _accountService.DeletePhotoAsync(CurrentUserId));

        /// <summary>
        /// Change my password. Every other device is signed out and this device gets a fresh pair of tokens
        /// (the old access token stops working at once).
        /// </summary>
        [HttpPut("password")]
        [EnableRateLimiting(RateLimitPolicies.Auth)]
        [ProducesResponseType(typeof(ApiResponse<AuthResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> ChangePassword(ChangeMyPasswordDto input)
            => ToResponse(await _authService.ChangePasswordAsync(CurrentUserId, input, GetClientInfo()));
    }
}
