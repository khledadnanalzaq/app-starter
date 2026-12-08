using AppStarter.Domain.Extensions;
using AppStarter.Domain.Constants;
﻿using AutoMapper;
using AppStarter.Application.Dtos.Banners;
using AppStarter.Application.Dtos.Common.Pagination;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.Banners;
using AppStarter.Application.Services.FileService;
using AppStarter.Domain.Models;
using AppStarter.Infrastructure.DbContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq.Dynamic.Core;

namespace AppStarter.Infrastructure.Services.Banners
{
    public class BannersService : IBannersService
    {
        private static readonly string[] SortableColumns = ["Title", "Description", "OptionalLink", "IsActive", "DateCreated"];

        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly IFileService _fileService;
        private readonly ILogger<BannersService> _logger;


        public BannersService(
            ApplicationDbContext context,
            IMapper mapper,
            IFileService fileService,
            ILogger<BannersService> logger)
        {
            _context = context;
            _mapper = mapper;
            _fileService = fileService;
            _logger = logger;
        }

        public async Task<PagedResultDto<List<BannerDto>>> GetAllAsync(PagedResultRequestDto<BannerDto> input)
        {
            var keyword = input.SearchValue.Keyword?.Trim().ToLower();

            IQueryable<Banner> banners = _context.Banners
                .AsNoTracking()
                .WhereIf(!string.IsNullOrEmpty(keyword), x => x.Title.ToLower().Contains(keyword!))
                .WhereIf(input.SearchValue.IsActive != null, x => x.IsActive == input.SearchValue.IsActive);

            // Sorting. The column comes from the client, so it is NEVER put into the query as it is:
            // only a column from this list is used (Dynamic LINQ would run any expression it is given).
            var sortColumn = SortableColumns.FirstOrDefault(c => c.Equals(input.SortColumn, StringComparison.OrdinalIgnoreCase));
            if (sortColumn != null)
            {
                var sortDirection = string.Equals(input.SortColumnDirection, "desc", StringComparison.OrdinalIgnoreCase) ? "descending" : "ascending";
                banners = banners.OrderBy($"{sortColumn} {sortDirection}");
            }
            else
            {
                banners = banners.OrderBy(x => x.DateCreated);
            }

            return new PagedResultDto<List<BannerDto>>()
            {
                Data = _mapper.Map<List<BannerDto>>(await banners.Skip(input.Skip).Take(input.PageSize).ToListAsync()),
                TotalCount = await banners.CountAsync()
            };
        }

        public async Task<CreateEditBannerDto> GetByIdOrDefaultAsync(int id)
        {
            var banner = await _context.Banners.FindAsync(id);

            if (banner == null)
                return new CreateEditBannerDto();

            return _mapper.Map<CreateEditBannerDto>(banner);
        }

        public async Task<OperationResult> CreateAsync(CreateEditBannerDto input)
        {
            try
            {
                // The image path comes from the form, so it must point to a real file in the banners folder.
                if (!UploadPaths.IsInFolder(input.BannerImage, UploadPaths.BannersFolder))
                    return OperationResult.Failure(Global.InvalidFilePath);

                var banner = _mapper.Map<Banner>(input);

                await _context.Banners.AddAsync(banner);
                await _context.SaveChangesAsync();

                return OperationResult.Succeeded(returnId: banner.Id); // the API answers 201 with the new id
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while creating a banner.");
                return OperationResult.Failure();
            }
        }

        public async Task<OperationResult> UpdateAsync(CreateEditBannerDto input)
        {
            try
            {
                if (!UploadPaths.IsEmptyOrInFolder(input.BannerImage, UploadPaths.BannersFolder))
                    return OperationResult.Failure(Global.InvalidFilePath);

                var existingBanner = await _context.Banners.FindAsync(input.Id);

                if (existingBanner == null)
                    return OperationResult.NotFound();

                // Keep the current image if a new image is not uploaded.
                var oldImage = existingBanner.BannerImage;

                _mapper.Map(input, existingBanner);

                if (string.IsNullOrWhiteSpace(input.BannerImage))
                {
                    existingBanner.BannerImage = oldImage;
                }

                _context.Banners.Update(existingBanner);
                await _context.SaveChangesAsync();

                // Saved: the replaced image file is not used any more.
                if (!string.IsNullOrEmpty(oldImage) && oldImage != existingBanner.BannerImage)
                    _fileService.DeleteFile(oldImage);

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while editing banner {BannerId}.", input.Id);
                return OperationResult.Failure();
            }
        }

        public async Task<OperationResult> ToggleActivationAsync(int id)
        {
            try
            {
                var banner = await _context.Banners.FindAsync(id);

                if (banner == null)
                    return OperationResult.NotFound();

                banner.IsActive = !banner.IsActive;
                await _context.SaveChangesAsync();

                return OperationResult.Succeeded(
                    banner.IsActive ? Global.ActivatedSuccessfully : Global.DeactivatedSuccessfully);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while toggling activation for banner {BannerId}.", id);
                return OperationResult.Failure();
            }
        }

        public async Task<OperationResult> DeleteAsync(int id)
        {
            try
            {
                var banner = await _context.Banners.FindAsync(id);

                if (banner == null)
                    return OperationResult.NotFound();

                banner.IsDeleted = true;
                banner.IsActive = false;

                if (banner.BannerImage != null)
                {
                    _fileService.DeleteFile(banner.BannerImage);
                    banner.BannerImage = null;
                }

                _context.Banners.Update(banner);
                await _context.SaveChangesAsync();

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting banner {BannerId}.", id);
                return OperationResult.Failure();
            }
        }
    }
}
