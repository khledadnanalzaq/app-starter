using AppStarter.Application.Common;
using AppStarter.Application.Dtos.Auth;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.Account;
using AppStarter.Application.Services.FileService;
using AppStarter.Domain.Constants;
using AppStarter.Infrastructure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AppStarter.Infrastructure.Services.Account
{
    public class AccountService : IAccountService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IFileService _fileService;
        private readonly ILogger<AccountService> _logger;

        public AccountService(UserManager<ApplicationUser> userManager, IFileService fileService, ILogger<AccountService> logger)
        {
            _userManager = userManager;
            _fileService = fileService;
            _logger = logger;
        }

        public async Task<OperationResult<UserInfoDto>> GetMeAsync(int userId)
        {
            var user = await _userManager.FindByIdAsync(userId.ToString());
            return user == null
                ? OperationResult<UserInfoDto>.NotFound(Global.UserNotFound)
                : OperationResult<UserInfoDto>.Succeeded(await ToDtoAsync(user));
        }

        public async Task<OperationResult<UserInfoDto>> UpdateMeAsync(int userId, UpdateMyAccountDto input)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return OperationResult<UserInfoDto>.NotFound(Global.UserNotFound);

                string? phone = null;
                if (!string.IsNullOrWhiteSpace(input.PhoneNumber))
                {
                    phone = ContactIdentifier.NormalizePhone(input.PhoneNumber);
                    if (phone == null)
                        return OperationResult<UserInfoDto>.Failure(Global.InvalidPhone);

                    if (phone != user.PhoneNumber && await _userManager.Users.AnyAsync(u => u.PhoneNumber == phone))
                        return OperationResult<UserInfoDto>.Conflict(Global.PhoneAlreadyRegistered);
                }

                user.FullName = input.FullName.Trim();
                user.Gender = input.Gender;

                if (phone != user.PhoneNumber)
                {
                    user.PhoneNumber = phone;
                    user.PhoneNumberConfirmed = false; // a new number is not confirmed yet
                }

                var result = await _userManager.UpdateAsync(user);
                if (!result.Succeeded)
                    return OperationResult<UserInfoDto>.Failure(string.Join(" ", result.Errors.Select(e => e.Description)));

                return OperationResult<UserInfoDto>.Succeeded(await ToDtoAsync(user));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating the account of user {UserId}.", userId);
                return OperationResult<UserInfoDto>.Failure();
            }
        }

        public async Task<OperationResult<UserInfoDto>> UpdatePhotoAsync(int userId, IFormFile file)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return OperationResult<UserInfoDto>.NotFound(Global.UserNotFound);

                // Extension + size + the real content of the file (magic bytes), same check as the admin panel.
                await using (var stream = file.OpenReadStream())
                {
                    var error = ImageFileValidator.Validate(file.FileName, file.Length, stream);
                    if (error != null)
                        return OperationResult<UserInfoDto>.Failure(error);
                }

                var oldPhoto = user.ProfilePhotoPath;
                user.ProfilePhotoPath = await _fileService.SaveFileAsync(file, UploadPaths.UserProfilePhotosFolder);

                var result = await _userManager.UpdateAsync(user);
                if (!result.Succeeded)
                {
                    _fileService.DeleteFile(user.ProfilePhotoPath); // saved but not used: don't leave it behind
                    return OperationResult<UserInfoDto>.Failure(string.Join(" ", result.Errors.Select(e => e.Description)));
                }

                _fileService.DeleteFile(oldPhoto); // only after the new one is saved
                return OperationResult<UserInfoDto>.Succeeded(await ToDtoAsync(user));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while saving the photo of user {UserId}.", userId);
                return OperationResult<UserInfoDto>.Failure();
            }
        }

        public async Task<OperationResult<UserInfoDto>> DeletePhotoAsync(int userId)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return OperationResult<UserInfoDto>.NotFound(Global.UserNotFound);

                var oldPhoto = user.ProfilePhotoPath;
                user.ProfilePhotoPath = null;

                var result = await _userManager.UpdateAsync(user);
                if (!result.Succeeded)
                    return OperationResult<UserInfoDto>.Failure(string.Join(" ", result.Errors.Select(e => e.Description)));

                _fileService.DeleteFile(oldPhoto);
                return OperationResult<UserInfoDto>.Succeeded(await ToDtoAsync(user));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while removing the photo of user {UserId}.", userId);
                return OperationResult<UserInfoDto>.Failure();
            }
        }

        private async Task<UserInfoDto> ToDtoAsync(ApplicationUser user) => new()
        {
            Id = user.Id,
            FullName = user.FullName,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email,
            PhoneNumber = user.PhoneNumber,
            Gender = user.Gender,
            ProfilePhotoPath = user.ProfilePhotoPath,
            Roles = (await _userManager.GetRolesAsync(user)).ToList(),
        };
    }
}
