using AppStarter.Application.Dtos.ApplicationRoles;
using AppStarter.Application.Dtos.Common.Pagination;
using System;
using System.Collections.Generic;
using System.Text;

namespace AppStarter.Application.Services.ApplicationRoles
{
    public interface IApplicationRolesService
    {
        Task<PagedResultDto<List<ApplicationRoleDto>>> GetAllAsync(PagedResultRequestDto<ApplicationRoleDto> input);
        Task<CreateEditApplicationRoleDto> GetByIdOrDefaultAsync(int id);
        Task<OperationResult> CreateAsync(CreateEditApplicationRoleDto input);
        Task<OperationResult> UpdateAsync(CreateEditApplicationRoleDto input);
        Task<OperationResult> DeleteAsync(int id);
    }
}
