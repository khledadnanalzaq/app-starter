using System.Net;
using AppStarter.Application.Common;
using AppStarter.Application.Dtos.Auth;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.Auth;
using AppStarter.Application.Services.Notifications;
using AppStarter.Infrastructure.DbContext;
using AppStarter.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AppStarter.Infrastructure.Services.Auth
{
    public class PasswordResetService : IPasswordResetService
    {
        // The code is tied to this purpose: a code made for "reset password" can't be used for anything else.
        private const string Purpose = "AppStarter.ResetPassword";

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;
        private readonly IEmailSender _emailSender;
        private readonly ISmsSender _smsSender;
        private readonly ILogger<PasswordResetService> _logger;

        public PasswordResetService(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context,
            IEmailSender emailSender,
            ISmsSender smsSender,
            ILogger<PasswordResetService> logger)
        {
            _userManager = userManager;
            _context = context;
            _emailSender = emailSender;
            _smsSender = smsSender;
            _logger = logger;
        }

        // ============ Step 1: send the code ============
        public async Task<OperationResult> ForgotPasswordAsync(ForgotPasswordDto input)
        {
            try
            {
                var (kind, value) = ContactIdentifier.Parse(input.Identifier);
                if (kind == ContactKind.Invalid)
                    return OperationResult.Failure(Global.InvalidIdentifier);

                var user = await FindUserAsync(kind, value);

                if (user != null && user.IsActive && !user.IsDeleted)
                {
                    // Identity makes a 6-digit code from the user's secret stamp and the current time (TOTP).
                    // It is tied to the address/number, expires by itself after a few minutes, and stops working
                    // as soon as the password (security stamp) changes. We don't store anything.
                    var provider = kind == ContactKind.Email ? TokenOptions.DefaultEmailProvider : TokenOptions.DefaultPhoneProvider;
                    var code = await _userManager.GenerateUserTokenAsync(user, provider, Purpose);

                    if (kind == ContactKind.Email)
                        await _emailSender.SendAsync(user.Email!, Global.ResetCodeEmailSubject,
                            $"<p>{Global.Hello} {WebUtility.HtmlEncode(user.FullName)}</p><p>{string.Format(Global.ResetCodeEmailBody, $"<b>{code}</b>")}</p>");
                    else
                        await _smsSender.SendAsync(user.PhoneNumber!, string.Format(Global.ResetCodeSms, code));
                }

                // The same answer whether the account exists or not.
                return OperationResult.Succeeded(Global.ResetCodeSentIfExists);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while sending a password reset code.");
                return OperationResult.Failure();
            }
        }

        // ============ Step 2: check the code ============
        public async Task<OperationResult<ResetTokenDto>> VerifyCodeAsync(VerifyCodeDto input)
        {
            try
            {
                var (kind, value) = ContactIdentifier.Parse(input.Identifier);
                var user = kind == ContactKind.Invalid ? null : await FindUserAsync(kind, value);

                if (user == null || !user.IsActive || user.IsDeleted || await _userManager.IsLockedOutAsync(user))
                    return OperationResult<ResetTokenDto>.Failure(Global.InvalidCode);

                var provider = kind == ContactKind.Email ? TokenOptions.DefaultEmailProvider : TokenOptions.DefaultPhoneProvider;

                if (!await _userManager.VerifyUserTokenAsync(user, provider, Purpose, input.Code.Trim()))
                {
                    // A wrong code counts like a wrong password: after 5 the account is locked for a few minutes,
                    // so nobody can try the million possible 6-digit codes.
                    await _userManager.AccessFailedAsync(user);
                    return OperationResult<ResetTokenDto>.Failure(Global.InvalidCode);
                }

                // The code is right: trade it for a reset token (valid for a short time, see AddApiAuthServices).
                var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
                return OperationResult<ResetTokenDto>.Succeeded(new ResetTokenDto { ResetToken = resetToken });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while checking a password reset code.");
                return OperationResult<ResetTokenDto>.Failure();
            }
        }

        // ============ Step 3: the new password ============
        public async Task<OperationResult> ResetPasswordAsync(ResetPasswordDto input)
        {
            try
            {
                var (kind, value) = ContactIdentifier.Parse(input.Identifier);
                var user = kind == ContactKind.Invalid ? null : await FindUserAsync(kind, value);

                if (user == null || !user.IsActive || user.IsDeleted)
                    return OperationResult.Failure(Global.InvalidResetToken);

                var result = await _userManager.ResetPasswordAsync(user, input.ResetToken, input.NewPassword);
                if (!result.Succeeded)
                    return OperationResult.Failure(result.Errors.Any(e => e.Code == nameof(IdentityErrorDescriber.InvalidToken))
                        ? Global.InvalidResetToken
                        : string.Join(" ", result.Errors.Select(e => e.Description)));

                await _userManager.ResetAccessFailedCountAsync(user);

                // Whoever knew the old password is signed out everywhere.
                await _context.RefreshTokens
                    .Where(t => t.UserId == user.Id && t.RevokedAtUtc == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAtUtc, DateTime.UtcNow));

                return OperationResult.Succeeded(Global.PasswordChanged);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while resetting a password.");
                return OperationResult.Failure();
            }
        }

        private Task<ApplicationUser?> FindUserAsync(ContactKind kind, string value)
            => kind == ContactKind.Email
                ? _userManager.FindByEmailAsync(value)!
                : _userManager.Users.FirstOrDefaultAsync(u => u.PhoneNumber == value)!;
    }
}
