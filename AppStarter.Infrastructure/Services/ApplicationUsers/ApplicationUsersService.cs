using AutoMapper;
using AppStarter.Application.Dtos.ApplicationRoles;
using AppStarter.Application.Dtos.ApplicationUsers;
using AppStarter.Application.Dtos.Common.Pagination;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.ApplicationUsers;
using AppStarter.Application.Services.FileService;
using AppStarter.Application.Services.PermissionService;
using AppStarter.Domain.Constants;
using AppStarter.Domain.Enums;
using AppStarter.Domain.Extensions;
using AppStarter.Infrastructure.DbContext;
using AppStarter.Infrastructure.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq.Dynamic.Core;
using System.Security.Claims;
using System.Text;

namespace AppStarter.Infrastructure.Services.ApplicationUsers
{
    public class ApplicationUsersService : IApplicationUsersService
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly IMapper _mapper;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IFileService _fileService;
        private readonly IPermissionService _permissionService;
        private readonly ILogger<ApplicationUsersService> _logger;

        private const string ExcludedRoleName = RoleNames.User;

        public ApplicationUsersService
            (ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager,
            IMapper mapper,
            IHttpContextAccessor httpContextAccessor,
            IFileService fileService,
            IPermissionService permissionService,
            ILogger<ApplicationUsersService> logger)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
            _mapper = mapper;
            _httpContextAccessor = httpContextAccessor;
            _fileService = fileService;
            _permissionService = permissionService;
            _logger = logger;
        }

        public async Task<PagedResultDto<List<ApplicationUserDto>>> GetAllAsync(PagedResultRequestDto<ApplicationUserDto> input)
        {
            // Base user query excluding end users (role "User")
            var usersQuery =
                from u in _userManager.Users.AsNoTracking()
                where !u.IsDeleted
                join ur in _context.UserRoles on u.Id equals ur.UserId into urGroup
                from ur in urGroup.DefaultIfEmpty()
                join r in _context.Roles on ur.RoleId equals r.Id into rGroup
                from r in rGroup.DefaultIfEmpty()
                where r == null || r.Name != ExcludedRoleName
                select u;

            var keyword = input.SearchValue.Keyword?.Trim();
            usersQuery = usersQuery
                .WhereIf(!string.IsNullOrWhiteSpace(keyword),
                    x => x.FullName.Contains(keyword) || x.UserName.Contains(keyword))
                .WhereIf(input.SearchValue.IsActive != null,
                    x => x.IsActive == input.SearchValue.IsActive)
                .WhereIf(input.SearchValue.Gender >= 0,
                    x => x.Gender == input.SearchValue.Gender);

            // Filter by role if specified
            if (input.SearchValue.RoleId > 0)
            {
                usersQuery = from u in usersQuery
                             join ur in _context.UserRoles on u.Id equals ur.UserId
                             where ur.RoleId == input.SearchValue.RoleId
                             select u;
            }

            // Dynamic sorting
            if (!string.IsNullOrEmpty(input.SortColumn) && !string.IsNullOrEmpty(input.SortColumnDirection))
            {
                usersQuery = usersQuery.OrderBy($"{input.SortColumn} {input.SortColumnDirection}");
            }

            var totalCount = await usersQuery.CountAsync();

            //  Data pagination
            var usersList = await usersQuery
                .Skip(input.Skip)
                .Take(input.PageSize)
                .ToListAsync();

            var userIds = usersList.Select(u => u.Id).ToList();

            // Fetch roles for the displayed users only
            var userRolesWithNames = await (
                from ur in _context.UserRoles
                join r in _context.Roles on ur.RoleId equals r.Id
                where userIds.Contains(ur.UserId)
                select new { ur.UserId, RoleId = r.Id, RoleName = r.Name }
            ).ToListAsync();

            var userDtos = _mapper.Map<List<ApplicationUserDto>>(usersList);

            foreach (var userDto in userDtos)
            {
                var userRole = userRolesWithNames.FirstOrDefault(ur => ur.UserId == userDto.Id);
                if (userRole != null)
                {
                    userDto.RoleId = userRole.RoleId;
                    userDto.RoleName = userRole.RoleName;
                }
            }

            return new PagedResultDto<List<ApplicationUserDto>>
            {
                Data = userDtos,
                TotalCount = totalCount
            };
        }

        public async Task<List<ApplicationRoleDto>> GetRolesAsync()
        {
            var roles = await _roleManager.Roles
                .Where(r => r.Name != ExcludedRoleName)
                .ToListAsync();

            return _mapper.Map<List<ApplicationRoleDto>>(roles);
        }

        public async Task<string?> GetCurrentUserFullNameAsync()
        {
            var userIdString = _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(userIdString, out int userId))
            {
                var user = await _userManager.FindByIdAsync(userId.ToString());
                return user?.FullName;
            }

            return null;
        }

        public async Task<CreateEditApplicationUserDto> GetByIdOrDefaultAsync(int id)
        {
            var user = await _userManager.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);

            if (user == null)
                return new CreateEditApplicationUserDto();

            var userDto = _mapper.Map<CreateEditApplicationUserDto>(user);

            // Get role with user
            var roles = await _userManager.GetRolesAsync(user);
            if (roles != null && roles.Count > 0)
            {
                var role = await _roleManager.Roles.FirstOrDefaultAsync(r => r.Name == roles[0]);
                userDto.RoleId = role?.Id;
            }

            return userDto;
        }

        public async Task<OperationResult> CreateAsync(CreateEditApplicationUserDto input)
        {

            try
            {
                if (!UploadPaths.IsEmptyOrInFolder(input.ProfilePhotoPath, UploadPaths.UserProfilePhotosFolder))
                    return OperationResult.Failure(Global.InvalidFilePath);

                var existingUser = await _userManager.FindByNameAsync(input.UserName);
                if (existingUser != null)
                    return OperationResult.Failure(Global.UsernameAlreadyTaken);

                var user = _mapper.Map<ApplicationUser>(input);

                user.DateCreated = DateTime.UtcNow;
                user.IsDeleted = false;
                user.EmailConfirmed = true;
                user.PhoneNumberConfirmed = true;

                var creationResult = await _userManager.CreateAsync(user, input.Password);
                if (!creationResult.Succeeded)
                    return OperationResult.Failure(FormatIdentityErrors(creationResult.Errors));

                // Assign role after creation
                if (input.RoleId != null)
                {
                    var roleResult = await AssignUserRoleAsync(user, input.RoleId.Value);
                    if (!roleResult.Success)
                        return roleResult;
                }

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating user {UserName}.", input.UserName);
                return OperationResult.Failure(Global.Failed);
            }
        }

        public async Task<OperationResult> UpdateAsync(CreateEditApplicationUserDto input)
        {
            try
            {
                if (!UploadPaths.IsEmptyOrInFolder(input.ProfilePhotoPath, UploadPaths.UserProfilePhotosFolder))
                    return OperationResult.Failure(Global.InvalidFilePath);

                var user = await _userManager.FindByIdAsync(input.Id.ToString());
                if (user == null)
                    return OperationResult.NotFound(Global.UserNotFound);

                if (user.UserName != input.UserName)
                {
                    var existingUser = await _userManager.FindByNameAsync(input.UserName);
                    if (existingUser != null && existingUser.Id != user.Id)
                        return OperationResult.Failure(Global.UsernameAlreadyTaken);
                }

                user.FullName = input.FullName;
                user.UserName = input.UserName;
                user.Gender = input.Gender ?? Gender.Male;
                var oldPhoto = user.ProfilePhotoPath;
                user.ProfilePhotoPath = input.ProfilePhotoPath;
                user.IsActive = input.IsActive;

                // update role
                if (input.RoleId != null)
                {
                    var roleResult = await AssignUserRoleAsync(user, input.RoleId.Value);
                    if (!roleResult.Success)
                        return roleResult;
                }

                await _permissionService.InvalidateUserPermissionCacheAsync(user.Id);

                if (!string.IsNullOrWhiteSpace(input.Password))
                {
                    var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                    var passwordResult = await _userManager.ResetPasswordAsync(user, token, input.Password);
                    if (!passwordResult.Succeeded)
                        return OperationResult.Failure(FormatIdentityErrors(passwordResult.Errors));
                }

                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                    return OperationResult.Failure(FormatIdentityErrors(updateResult.Errors));

                // Saved: a replaced or removed photo file is not used any more.
                if (!string.IsNullOrEmpty(oldPhoto) && oldPhoto != user.ProfilePhotoPath)
                    _fileService.DeleteFile(oldPhoto);

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating user {UserId}.", input.Id);
                return OperationResult.Failure(Global.Failed);
            }
        }

        public async Task<OperationResult> ToggleActivationAsync(int id)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(id.ToString());
                if (user == null)
                    return OperationResult.NotFound(Global.UserNotFound);

                user.IsActive = !user.IsActive;

                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                    return OperationResult.Failure(FormatIdentityErrors(updateResult.Errors));

                var message = user.IsActive ? Global.ActivatedSuccessfully : Global.DeactivatedSuccessfully;
                return OperationResult.Succeeded(message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while toggling activation for user {UserId}.", id);
                return OperationResult.Failure(Global.Failed);
            }
        }

        public async Task<OperationResult> DeleteAsync(int id)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(id.ToString());
                if (user == null)
                {
                    return OperationResult.NotFound(Global.UserNotFound);
                }

                // Cannot delete the current user
                var currentUserId = int.Parse(_httpContextAccessor.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value);
                if (user.Id == currentUserId)
                {
                    return OperationResult.Failure(Global.CannotDeleteYourself);
                }

                // Cannot delete the last user
                var totalUsers = _userManager.Users.Count(u => !u.IsDeleted);
                if (totalUsers <= 1)
                {
                    return OperationResult.Failure(Global.CannotDeleteLastUser);
                }

                // Soft-delete the user
                user.UserName = await GenerateUniqueDeletedUsernameAsync(_userManager, user);
                user.IsDeleted = true;
                user.IsActive = false;
                user.PhoneNumberConfirmed = false;
                user.DateDeleted = DateTime.UtcNow;

                if (user.ProfilePhotoPath != null)
                {
                    _fileService.DeleteFile(user.ProfilePhotoPath);

                    user.ProfilePhotoPath = null;
                }

                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    return OperationResult.Failure(FormatIdentityErrors(updateResult.Errors));
                }

                // Remove user from roles
                var roles = await _userManager.GetRolesAsync(user);
                if (roles.Any())
                {
                    await _userManager.RemoveFromRolesAsync(user, roles);
                }

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting user {UserId}.", id);
                return OperationResult.Failure(Global.Failed);
            }
        }

        public async Task<UserHeaderDto> GetUserBasicInfoAsync(int userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == userId);
            if (user == null) return null;

            return new UserHeaderDto
            {
                FullName = user.FullName,
                Gender = user.Gender,
                ProfilePhotoPath = string.IsNullOrEmpty(user.ProfilePhotoPath)
                    ? DefaultImages.UserAvatar
                    : user.ProfilePhotoPath
            };
        }

        public async Task<MyProfileDto> GetMyProfileAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            return user != null
                ? _mapper.Map<MyProfileDto>(user)
                : new MyProfileDto();
        }

        public async Task<OperationResult> EditMyProfileAsync(int userId, MyProfileDto input)
        {
            try
            {
                // The id comes from the signed-in user (never from the form), so nobody can edit another account.
                if (!UploadPaths.IsEmptyOrInFolder(input.ProfilePhotoPath, UploadPaths.UserProfilePhotosFolder))
                    return OperationResult.Failure(Global.InvalidFilePath);

                var user = await _userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                    return OperationResult.NotFound(Global.UserNotFound);

                var oldPhoto = user.ProfilePhotoPath;

                _mapper.Map(input, user);

                var updateResult = await _userManager.UpdateAsync(user);
                if (!updateResult.Succeeded)
                {
                    return OperationResult.Failure(FormatIdentityErrors(updateResult.Errors));
                }

                if (!string.IsNullOrEmpty(oldPhoto) && oldPhoto != user.ProfilePhotoPath)
                    _fileService.DeleteFile(oldPhoto);

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while editing profile for user {UserId}.", userId);
                return OperationResult.Failure(Global.Failed);
            }
        }

        public async Task<OperationResult> ChangePasswordAsync(string userId, ChangePasswordDto input)
        {
            try
            {
                var user = await _userManager.FindByIdAsync(userId);
                if (user == null)
                    return OperationResult.NotFound(Global.UserNotFound);

                var changeResult = await _userManager.ChangePasswordAsync(user, input.CurrentPassword, input.NewPassword);
                if (!changeResult.Succeeded)
                {
                    return OperationResult.Failure(FormatIdentityErrors(changeResult.Errors));
                }

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while changing password for user {UserId}.", userId);
                return OperationResult.Failure(Global.Failed);
            }
        }

        private static string FormatIdentityErrors(IEnumerable<IdentityError> errors)
        {
            return string.Join("<br>", errors.Select(e => e.Description));
        }

        private async Task<OperationResult> AssignUserRoleAsync(ApplicationUser user, int roleId)
        {
            var currentRoles = await _userManager.GetRolesAsync(user);
            var newRole = await _roleManager.FindByIdAsync(roleId.ToString());

            if (newRole == null)
                return OperationResult.Failure(Global.RoleNotFound);

            if (currentRoles.Contains(newRole.Name))
                return OperationResult.Succeeded();

            if (currentRoles.Any())
            {
                var removeResult = await _userManager.RemoveFromRolesAsync(user, currentRoles);
                if (!removeResult.Succeeded)
                    return OperationResult.Failure(FormatIdentityErrors(removeResult.Errors));
            }

            var addResult = await _userManager.AddToRoleAsync(user, newRole.Name);
            if (!addResult.Succeeded)
                return OperationResult.Failure(FormatIdentityErrors(addResult.Errors));

            return OperationResult.Succeeded();
        }

        private async Task<string> GenerateUniqueDeletedUsernameAsync(UserManager<ApplicationUser> userManager, ApplicationUser user)
        {
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            var baseUsername = $"{user.UserName}_ID{user.Id}_deleted_{timestamp}";
            var newUsername = baseUsername;
            int attempt = 1;

            while (await userManager.FindByNameAsync(newUsername) != null)
            {
                newUsername = $"{baseUsername}_{attempt++}";
            }

            return newUsername;
        }
    }
}