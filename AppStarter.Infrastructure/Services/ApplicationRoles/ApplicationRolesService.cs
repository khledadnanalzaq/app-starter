using AutoMapper;
using AppStarter.Application.Dtos.ApplicationRoles;
using AppStarter.Application.Dtos.Common.Pagination;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.ApplicationRoles;
using AppStarter.Domain.Constants;
using AppStarter.Domain.Extensions;
using AppStarter.Infrastructure.DbContext;
using AppStarter.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq.Dynamic.Core;

namespace AppStarter.Infrastructure.Services.ApplicationRoles
{
    public class ApplicationRolesService : IApplicationRolesService
    {
        private readonly ApplicationDbContext _dbContext;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IMapper _mapper;
        private readonly ILogger<ApplicationRolesService> _logger;
        private static readonly string[] ExcludedRoles = { RoleNames.User, RoleNames.SuperAdmin };

        public ApplicationRolesService
            (ApplicationDbContext dbContext,
            RoleManager<ApplicationRole> roleManager,
            UserManager<ApplicationUser> userManager,
            IMapper mapper,
            ILogger<ApplicationRolesService> logger)
        {
            _dbContext = dbContext;
            _roleManager = roleManager;
            _userManager = userManager;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<PagedResultDto<List<ApplicationRoleDto>>> GetAllAsync(PagedResultRequestDto<ApplicationRoleDto> input)
        {
            IQueryable<ApplicationRole> roles = _roleManager.Roles
                .AsNoTracking()
                .Where(x => !ExcludedRoles.Contains(x.Name))
                .WhereIf(!string.IsNullOrWhiteSpace(input.SearchValue.Keyword),
                    x => x.Name.Contains(input.SearchValue.Keyword));

            if (!(string.IsNullOrEmpty(input.SortColumn) && string.IsNullOrEmpty(input.SortColumnDirection)))
                roles = roles.OrderBy(string.Concat(input.SortColumn, " ", input.SortColumnDirection));

            return new PagedResultDto<List<ApplicationRoleDto>>()
            {
                Data = _mapper.Map<List<ApplicationRoleDto>>(await roles.Skip(input.Skip).Take(input.PageSize).ToListAsync()),
                TotalCount = await roles.CountAsync()
            };
        }

        public async Task<CreateEditApplicationRoleDto> GetByIdOrDefaultAsync(int id)
        {
            var role = await _roleManager.FindByIdAsync(id.ToString());
            if (role == null || ExcludedRoles.Contains(role.Name))
                return new CreateEditApplicationRoleDto();

            return _mapper.Map<CreateEditApplicationRoleDto>(role);
        }

        public async Task<OperationResult> CreateAsync(CreateEditApplicationRoleDto input)
        {
            try
            {
                if (await _roleManager.RoleExistsAsync(input.Name))
                    return OperationResult.Failure(Global.RoleAlreadyExists);

                var role = _mapper.Map<ApplicationRole>(input);

                var createResult = await _roleManager.CreateAsync(role);
                if (!createResult.Succeeded)
                    return OperationResult.Failure(string.Join("<br>", createResult.Errors.Select(e => e.Description)));

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating role {RoleName}.", input.Name);
                return OperationResult.Failure(Global.Failed);
            }
        }

        public async Task<OperationResult> UpdateAsync(CreateEditApplicationRoleDto input)
        {
            try
            {
                var role = await _roleManager.FindByIdAsync(input.Id.ToString());
                if (role == null)
                    return OperationResult.Failure(Global.RoleNotFound);

                if (ExcludedRoles.Contains(role.Name))
                    return OperationResult.Failure(Global.CannotModifyRole);

                var existingRole = await _roleManager.FindByNameAsync(input.Name);
                if (existingRole != null && existingRole.Id != role.Id)
                    return OperationResult.Failure(Global.RoleAlreadyExists);

                role.Name = input.Name;

                var updateResult = await _roleManager.UpdateAsync(role);
                if (!updateResult.Succeeded)
                    return OperationResult.Failure(string.Join("<br>", updateResult.Errors.Select(e => e.Description)));

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while updating role {RoleId}.", input.Id);
                return OperationResult.Failure(Global.Failed);
            }
        }

        public async Task<OperationResult> DeleteAsync(int id)
        {
            try
            {
                var role = await _roleManager.FindByIdAsync(id.ToString());
                if (role == null)
                    return OperationResult.Failure(Global.RoleNotFound);

                if (ExcludedRoles.Contains(role.Name))
                    return OperationResult.Failure(Global.CannotDeleteRole);

                var usersInRole = await _userManager.GetUsersInRoleAsync(role.Name);
                if (usersInRole.Any())
                    return OperationResult.Failure(Global.CannotDeleteRoleAssignedToUsers);

                // Remove all permissions for this role to prevent FK conflict
                var rolePermissions = _dbContext.RolePermissions.Where(rp => rp.RoleId == role.Id);
                _dbContext.RolePermissions.RemoveRange(rolePermissions);

                var deleteResult = await _roleManager.DeleteAsync(role);
                if (!deleteResult.Succeeded)
                    return OperationResult.Failure(string.Join("<br>", deleteResult.Errors.Select(e => e.Description)));

                await _dbContext.SaveChangesAsync();

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting role {RoleId}.", id);
                return OperationResult.Failure(Global.Failed);
            }
        }
    }
}