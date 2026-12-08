using AppStarter.Application.Dtos.Banners;
using AppStarter.Application.Dtos.Category;
using AppStarter.Application.Dtos.Common.Pagination;
using System;
using System.Collections.Generic;
using System.Text;

namespace AppStarter.Application.Services.Categories
{
    public interface ICategoryService
    {
        Task<PagedResultDto<List<CategoryDto>>> GetAllAsync(PagedResultRequestDto<CategoryDto> input);

        Task<CreateEditCategoryDto> GetByIdOrDefaultAsync(int id);

        Task<OperationResult> CreateAsync(CreateEditCategoryDto input);

        Task<OperationResult> UpdateAsync(CreateEditCategoryDto input);
        Task<OperationResult> ToggleActivationAsync(int id);
        Task<OperationResult> DeleteAsync(int id);
    }
}
