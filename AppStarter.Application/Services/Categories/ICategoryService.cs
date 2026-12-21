using AppStarter.Application.Dtos.Category;
using AppStarter.Application.Dtos.Common.Pagination;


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
