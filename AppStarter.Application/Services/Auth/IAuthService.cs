using AppStarter.Application.Dtos.Auth;

namespace AppStarter.Application.Services.Auth
{
    /// <summary>Everything about signing in to the API (used by AuthController and AccountController).</summary>
    public interface IAuthService
    {
        /// <summary>Creates an account with the "User" role and signs it in.</summary>
        Task<OperationResult<AuthResponseDto>> RegisterAsync(RegisterDto input, ClientInfo client);

        /// <summary>Checks the password and returns a pair of tokens (access + refresh).</summary>
        Task<OperationResult<AuthResponseDto>> LoginAsync(LoginDto input, ClientInfo client);

        /// <summary>Trades a refresh token for a new pair; the old refresh token is used up.</summary>
        Task<OperationResult<AuthResponseDto>> RefreshAsync(string refreshToken, ClientInfo client);

        /// <summary>Signs out ONE device: its refresh token stops working.</summary>
        Task<OperationResult> LogoutAsync(string refreshToken);

        /// <summary>Signs out EVERY device: all refresh tokens stop, and all access tokens at once.</summary>
        Task<OperationResult> LogoutAllAsync(int userId);

        /// <summary>Changes the password, signs out all other devices and gives this device new tokens.</summary>
        Task<OperationResult<AuthResponseDto>> ChangePasswordAsync(int userId, ChangeMyPasswordDto input, ClientInfo client);
    }
}
