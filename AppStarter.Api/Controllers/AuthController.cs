using AppStarter.Application.Dtos.Auth;
using AppStarter.Application.Services.Auth;
using AppStarter.Api.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace AppStarter.Api.Controllers
{
    /// <summary>
    /// Sign in and out.   POST /api/auth/register | login | refresh | logout | logout-all
    /// REST reminder: the URL names the thing, the verb (POST, GET, PUT, DELETE) says what to do, the status code says how it went.
    /// </summary>
    [Route("api/auth")]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public class AuthController : BaseApiController
    {
        private readonly IAuthService _authService;
        private readonly IPasswordResetService _passwordResetService;

        public AuthController(IAuthService authService, IPasswordResetService passwordResetService)
        {
            _authService = authService;
            _passwordResetService = passwordResetService;
        }

        /// <summary>Create an account (role "User") and sign it in.</summary>
        [HttpPost("register")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<AuthResponseDto>), StatusCodes.Status201Created)]
        public async Task<IActionResult> Register(RegisterDto input)
            => ToResponse(await _authService.RegisterAsync(input, GetClientInfo()), StatusCodes.Status201Created);

        /// <summary>Sign in with email (or user name) and password. Returns an access token and a refresh token.</summary>
        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<AuthResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Login(LoginDto input)
            => ToResponse(await _authService.LoginAsync(input, GetClientInfo()));

        /// <summary>Trade a refresh token for a new pair of tokens (the old refresh token stops working).</summary>
        [HttpPost("refresh")]
        [AllowAnonymous] // the access token is probably expired when the app calls this
        [ProducesResponseType(typeof(ApiResponse<AuthResponseDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> Refresh(RefreshTokenDto input)
            => ToResponse(await _authService.RefreshAsync(input.RefreshToken, GetClientInfo()));

        /// <summary>Sign out THIS device (its refresh token stops working).</summary>
        [HttpPost("logout")]
        [AllowAnonymous]
        public async Task<IActionResult> Logout(RefreshTokenDto input)
            => ToResponse(await _authService.LogoutAsync(input.RefreshToken));

        // ---------------- Forgot password: 3 steps ----------------

        /// <summary>
        /// Step 1. Send a 6-digit code to an email address (by email) or a phone number (by SMS).
        /// The answer is the same whether the account exists or not.
        /// </summary>
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordDto input)
            => ToResponse(await _passwordResetService.ForgotPasswordAsync(input));

        /// <summary>Step 2. Send the code back; if it is right you get a short-lived reset token.</summary>
        [HttpPost("verify-code")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(ApiResponse<ResetTokenDto>), StatusCodes.Status200OK)]
        public async Task<IActionResult> VerifyCode(VerifyCodeDto input)
            => ToResponse(await _passwordResetService.VerifyCodeAsync(input));

        /// <summary>Step 3. Choose the new password with the reset token. You are signed out of every device.</summary>
        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword(ResetPasswordDto input)
            => ToResponse(await _passwordResetService.ResetPasswordAsync(input));

        /// <summary>Sign out EVERY device of the user.</summary>
        [HttpPost("logout-all")]
        [Authorize]
        public async Task<IActionResult> LogoutAll()
            => ToResponse(await _authService.LogoutAllAsync(CurrentUserId));
    }
}
