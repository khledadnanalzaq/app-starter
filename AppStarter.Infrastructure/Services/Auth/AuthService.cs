using AppStarter.Application.Common;
using AppStarter.Application.Dtos.Auth;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.Auth;
using AppStarter.Domain.Constants;
using AppStarter.Domain.Models;
using AppStarter.Infrastructure.Auth;
using AppStarter.Infrastructure.DbContext;
using AppStarter.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AppStarter.Infrastructure.Services.Auth
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly ApplicationDbContext _context;
        private readonly JwtTokenFactory _tokenFactory;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            ApplicationDbContext context,
            JwtTokenFactory tokenFactory,
            ILogger<AuthService> logger)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _tokenFactory = tokenFactory;
            _logger = logger;
        }

        // ============================ Register ============================
        public async Task<OperationResult<AuthResponseDto>> RegisterAsync(RegisterDto input, ClientInfo client)
        {
            try
            {
                var email = input.Email.Trim().ToLowerInvariant();

                string? phone = null;
                if (!string.IsNullOrWhiteSpace(input.PhoneNumber))
                {
                    phone = ContactIdentifier.NormalizePhone(input.PhoneNumber);
                    if (phone == null)
                        return OperationResult<AuthResponseDto>.Failure(Global.InvalidPhone);
                }

                if (await _userManager.FindByEmailAsync(email) != null || await _userManager.FindByNameAsync(email) != null)
                    return OperationResult<AuthResponseDto>.Conflict(Global.EmailAlreadyRegistered);

                if (phone != null && await _userManager.Users.AnyAsync(u => u.PhoneNumber == phone))
                    return OperationResult<AuthResponseDto>.Conflict(Global.PhoneAlreadyRegistered);

                // The "User" role is created by the admin panel when it starts (DbSeeder).
                if (!await _roleManager.RoleExistsAsync(RoleNames.User))
                {
                    _logger.LogError("The role {Role} does not exist. Run AppStarter.Web once so the database is seeded.", RoleNames.User);
                    return OperationResult<AuthResponseDto>.Failure();
                }

                var user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = input.FullName.Trim(),
                    Gender = input.Gender,
                    PhoneNumber = phone,
                    IsActive = true,
                    DateCreated = DateTime.UtcNow,
                    // Not confirmed: a real project sends a confirmation email/SMS here (see docs). The reset-password
                    // flow below does not need it, because the code is sent to the address itself.
                    EmailConfirmed = false,
                    PhoneNumberConfirmed = false,
                };

                var created = await _userManager.CreateAsync(user, input.Password);
                if (!created.Succeeded)
                    return OperationResult<AuthResponseDto>.Failure(FormatErrors(created.Errors));

                var inRole = await _userManager.AddToRoleAsync(user, RoleNames.User);
                if (!inRole.Succeeded)
                {
                    await _userManager.DeleteAsync(user); // no half-made account
                    return OperationResult<AuthResponseDto>.Failure(FormatErrors(inRole.Errors));
                }

                return OperationResult<AuthResponseDto>.Succeeded(await IssueTokensAsync(user, client), Global.OperationSuccess, user.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while registering {Email}.", input.Email);
                return OperationResult<AuthResponseDto>.Failure();
            }
        }

        // ============================ Login ============================
        public async Task<OperationResult<AuthResponseDto>> LoginAsync(LoginDto input, ClientInfo client)
        {
            try
            {
                var login = input.UserName.Trim();
                var user = await _userManager.FindByNameAsync(login) ?? await _userManager.FindByEmailAsync(login);

                // The same message for "no such user", "deactivated" and "wrong password": the caller can't find out which accounts exist.
                if (user == null || !user.IsActive || user.IsDeleted)
                    return OperationResult<AuthResponseDto>.Unauthorized(Global.InvalidLogin);

                if (await _userManager.IsLockedOutAsync(user))
                    return OperationResult<AuthResponseDto>.Unauthorized(Global.AccountLockedOut);

                if (!await _userManager.CheckPasswordAsync(user, input.Password))
                {
                    await _userManager.AccessFailedAsync(user); // after 5 wrong passwords the account is locked for a few minutes
                    return OperationResult<AuthResponseDto>.Unauthorized(Global.InvalidLogin);
                }

                await _userManager.ResetAccessFailedCountAsync(user);
                await DeleteOldTokensAsync(user.Id);

                return OperationResult<AuthResponseDto>.Succeeded(await IssueTokensAsync(user, client));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while signing in {UserName}.", input.UserName);
                return OperationResult<AuthResponseDto>.Failure();
            }
        }

        // ============================ Refresh ============================
        public async Task<OperationResult<AuthResponseDto>> RefreshAsync(string refreshToken, ClientInfo client)
        {
            try
            {
                var hash = JwtTokenFactory.Hash(refreshToken);
                var stored = await _context.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);

                if (stored == null)
                    return OperationResult<AuthResponseDto>.Unauthorized(Global.InvalidRefreshToken);

                if (stored.RevokedAtUtc != null)
                {
                    // A token that was already REFRESHED (replaced by a newer one) shows up again: either a bug or a thief
                    // using a stolen copy. We can't tell which one is the real owner, so every session of this user is closed.
                    if (stored.ReplacedByTokenHash != null)
                    {
                        _logger.LogWarning("A used refresh token was presented again for user {UserId}: all sessions closed.", stored.UserId);
                        await RevokeAllAsync(stored.UserId);
                    }

                    // A token closed by logout, "sign out everywhere" or a password change is simply dead: a plain 401.
                    // (Closing every session here would let an old device sign the user out of their new devices.)
                    return OperationResult<AuthResponseDto>.Unauthorized(Global.InvalidRefreshToken);
                }

                if (stored.ExpiresAtUtc <= DateTime.UtcNow)
                    return OperationResult<AuthResponseDto>.Unauthorized(Global.InvalidRefreshToken);

                var user = await _userManager.FindByIdAsync(stored.UserId.ToString());
                if (user == null || !user.IsActive || user.IsDeleted)
                    return OperationResult<AuthResponseDto>.Unauthorized(Global.InvalidRefreshToken);

                // Rotation: the old token is used up, a new one takes its place.
                var response = await IssueTokensAsync(user, client, newHash =>
                {
                    stored.RevokedAtUtc = DateTime.UtcNow;
                    stored.ReplacedByTokenHash = newHash;
                });

                return OperationResult<AuthResponseDto>.Succeeded(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while refreshing a token.");
                return OperationResult<AuthResponseDto>.Failure();
            }
        }

        // ============================ Logout ============================
        public async Task<OperationResult> LogoutAsync(string refreshToken)
        {
            try
            {
                var hash = JwtTokenFactory.Hash(refreshToken);
                var stored = await _context.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash && t.RevokedAtUtc == null);

                if (stored != null)
                {
                    stored.RevokedAtUtc = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }

                // Always success: signing out twice, or with an unknown token, is not an error (the result is the same).
                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while signing out.");
                return OperationResult.Failure();
            }
        }

        public async Task<OperationResult> LogoutAllAsync(int userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return OperationResult.NotFound(Global.UserNotFound);

                await RevokeAllAsync(userId);

                // A new security stamp: every access token made before now is refused on its next call.
                await _userManager.UpdateSecurityStampAsync(user);

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while signing out user {UserId} everywhere.", userId);
                return OperationResult.Failure();
            }
        }

        // ============================ Change password ============================
        public async Task<OperationResult<AuthResponseDto>> ChangePasswordAsync(int userId, ChangeMyPasswordDto input, ClientInfo client)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return OperationResult<AuthResponseDto>.NotFound(Global.UserNotFound);

                var changed = await _userManager.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
                if (!changed.Succeeded)
                    return OperationResult<AuthResponseDto>.Failure(FormatErrors(changed.Errors));

                // Identity changed the security stamp, so every old access token is already dead.
                // Close every other device and give this one a fresh pair.
                await RevokeAllAsync(userId);

                return OperationResult<AuthResponseDto>.Succeeded(await IssueTokensAsync(user, client));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while changing the password of user {UserId}.", userId);
                return OperationResult<AuthResponseDto>.Failure();
            }
        }

        // ============================ Helpers ============================

        /// <summary>Makes the access + refresh pair, saves the refresh token (hash) and builds the answer.</summary>
        private async Task<AuthResponseDto> IssueTokensAsync(ApplicationUser user, ClientInfo client, Action<string>? beforeSave = null)
        {
            var roles = (await _userManager.GetRolesAsync(user)).ToList();
            var stamp = await _userManager.GetSecurityStampAsync(user);

            var access = _tokenFactory.CreateAccessToken(user, roles, stamp);
            var refresh = _tokenFactory.CreateRefreshToken();

            beforeSave?.Invoke(refresh.Hash);

            _context.RefreshTokens.Add(new RefreshToken
            {
                UserId = user.Id,
                TokenHash = refresh.Hash,
                ExpiresAtUtc = refresh.ExpiresAtUtc,
                CreatedByIp = client.IpAddress,
                DeviceInfo = client.DeviceInfo,
            });
            await _context.SaveChangesAsync();

            return new AuthResponseDto
            {
                AccessToken = access.Token,
                AccessTokenExpiresAtUtc = access.ExpiresAtUtc,
                RefreshToken = refresh.Token,
                RefreshTokenExpiresAtUtc = refresh.ExpiresAtUtc,
                User = new UserInfoDto
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    UserName = user.UserName ?? string.Empty,
                    Email = user.Email,
                    PhoneNumber = user.PhoneNumber,
                    Gender = user.Gender,
                    ProfilePhotoPath = user.ProfilePhotoPath,
                    Roles = roles,
                },
            };
        }

        private Task<int> RevokeAllAsync(int userId)
            => _context.RefreshTokens
                .Where(t => t.UserId == userId && t.RevokedAtUtc == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAtUtc, DateTime.UtcNow));

        // Housekeeping: rows that expired or were revoked more than a week ago are of no use.
        private Task<int> DeleteOldTokensAsync(int userId)
        {
            var limit = DateTime.UtcNow.AddDays(-7);
            return _context.RefreshTokens
                .Where(t => t.UserId == userId && (t.ExpiresAtUtc < limit || (t.RevokedAtUtc != null && t.RevokedAtUtc < limit)))
                .ExecuteDeleteAsync();
        }

        private static string FormatErrors(IEnumerable<IdentityError> errors)
            => string.Join(" ", errors.Select(e => e.Description));
    }
}
