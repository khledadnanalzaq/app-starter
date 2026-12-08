using AppStarter.Application.Dtos.Banners;
using AppStarter.Application.Dtos.Common.Pagination;

namespace AppStarter.Application.Services.Banners
{
    public interface IBannersService
    {
        Task<PagedResultDto<List<BannerDto>>> GetAllAsync(PagedResultRequestDto<BannerDto> input);

        Task<CreateEditBannerDto> GetByIdOrDefaultAsync(int id);

        Task<OperationResult> CreateAsync(CreateEditBannerDto input);

        Task<OperationResult> UpdateAsync(CreateEditBannerDto input);
        Task<OperationResult> ToggleActivationAsync(int id);
        Task<OperationResult> DeleteAsync(int id);
    }
}
