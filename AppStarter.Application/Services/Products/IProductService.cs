using AppStarter.Application.Dtos.Common.Pagination;
using AppStarter.Application.Dtos.Product;
using Microsoft.AspNetCore.Mvc.Rendering;


namespace AppStarter.Application.Services.Products
{
    public interface IProductService
    {
        Task<PagedResultDto<List<ProductDto>>> GetAllAsync(PagedResultRequestDto<ProductDto> input);

        Task<CreateEditProductDto> GetByIdOrDefaultAsync(int id);

        Task<OperationResult> CreateAsync(CreateEditProductDto input);

        Task<OperationResult> UpdateAsync(CreateEditProductDto input);
        Task<OperationResult> ToggleActivationAsync(int id);
        Task<OperationResult> DeleteAsync(int id);
        Task<IEnumerable<SelectListItem>> GetCategoriesAsync();
    }
}
