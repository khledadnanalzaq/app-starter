using AppStarter.Application.Dtos.ApplicationRoles;
using AppStarter.Application.Dtos.ApplicationUsers;
using AppStarter.Application.Dtos.Common.Pagination;

namespace AppStarter.Application.Services.ApplicationUsers
{
    public interface IApplicationUsersService
    {
        Task<PagedResultDto<List<ApplicationUserDto>>> GetAllAsync(PagedResultRequestDto<ApplicationUserDto> input);
        Task<CreateEditApplicationUserDto> GetByIdOrDefaultAsync(int id);
        Task<List<ApplicationRoleDto>> GetRolesAsync();
        Task<string?> GetCurrentUserFullNameAsync();
        Task<OperationResult> CreateAsync(CreateEditApplicationUserDto input);
        Task<OperationResult> UpdateAsync(CreateEditApplicationUserDto input);
        Task<OperationResult> ToggleActivationAsync(int id);
        Task<OperationResult> DeleteAsync(int id);
        Task<MyProfileDto> GetMyProfileAsync(string userId);
        Task<OperationResult> EditMyProfileAsync(int userId, MyProfileDto input);
        Task<OperationResult> ChangePasswordAsync(string userId, ChangePasswordDto input);
        Task<UserHeaderDto> GetUserBasicInfoAsync(int userId);
    }
}
