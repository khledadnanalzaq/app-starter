using AppStarter.Application.Dtos.Auth;

namespace AppStarter.Application.Services.Auth
{
    /// <summary>
    /// Forgot password for the API, in three steps. The user types an email OR a phone number:
    ///   email -> a 6-digit code by email      phone -> a 6-digit code by SMS
    ///   1. ForgotPasswordAsync   we send the code
    ///   2. VerifyCodeAsync       the user types the code; if it is right we give a short-lived reset token
    ///   3. ResetPasswordAsync    the user chooses a new password, using the reset token
    /// </summary>
    public interface IPasswordResetService
    {
        /// <summary>Always answers "if an account exists we sent a code", so nobody can find out who has an account.</summary>
        Task<OperationResult> ForgotPasswordAsync(ForgotPasswordDto input);

        Task<OperationResult<ResetTokenDto>> VerifyCodeAsync(VerifyCodeDto input);

        /// <summary>Saves the new password and signs the user out of every device.</summary>
        Task<OperationResult> ResetPasswordAsync(ResetPasswordDto input);
    }
}
