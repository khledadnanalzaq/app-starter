using AppStarter.Application.Dtos.Banners;
using AppStarter.Application.Dtos.Category;
using AppStarter.Application.Dtos.Common.Pagination;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.Categories;
using AppStarter.Domain.Constants;
using AppStarter.Domain.Extensions;
using AppStarter.Domain.Models;
using AppStarter.Infrastructure.DbContext;
using AppStarter.Infrastructure.Services.Banners;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq.Dynamic.Core;
using System.Text;

namespace AppStarter.Infrastructure.Services.Categories
{
    public class CategoryService: ICategoryService
    {
        private static readonly string[] SortableColumns = ["Name", "Description", "IsActive", "DateCreated"];

        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly ILogger<CategoryService> _logger;


        public CategoryService(
            ApplicationDbContext context,
            IMapper mapper,
            ILogger<CategoryService> logger)
        {
            _context = context;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<PagedResultDto<List<CategoryDto>>> GetAllAsync(PagedResultRequestDto<CategoryDto> input)
        {
            var keyword = input.SearchValue.Keyword?.Trim().ToLower();

            IQueryable<Category> category = _context.Categories
                .AsNoTracking()
                .WhereIf(!string.IsNullOrEmpty(keyword), x => x.Name.ToLower().Contains(keyword!))
                .WhereIf(input.SearchValue.IsActive != null, x => x.IsActive == input.SearchValue.IsActive);

            // Sorting. The column comes from the client, so it is NEVER put into the query as it is:
            // only a column from this list is used (Dynamic LINQ would run any expression it is given).
            var sortColumn = SortableColumns.FirstOrDefault(c => c.Equals(input.SortColumn, StringComparison.OrdinalIgnoreCase));
            if (sortColumn != null)
            {
                var sortDirection = string.Equals(input.SortColumnDirection, "desc", StringComparison.OrdinalIgnoreCase) ? "descending" : "ascending";
                category = category.OrderBy($"{sortColumn} {sortDirection}");
            }
            else
            {
                category = category.OrderBy(x => x.DateCreated);
            }

            return new PagedResultDto<List<CategoryDto>>()
            {
                Data = _mapper.Map<List<CategoryDto>>(await category.Skip(input.Skip).Take(input.PageSize).ToListAsync()),
                TotalCount = await category.CountAsync()
            };
        }

        public async Task<CreateEditCategoryDto> GetByIdOrDefaultAsync(int id)
        {
            var category = await _context.Categories.FindAsync(id);

            if (category == null)
                return new CreateEditCategoryDto();

            return _mapper.Map<CreateEditCategoryDto>(category);
        }

        public async Task<OperationResult> CreateAsync(CreateEditCategoryDto input)
        {
            try
            {
                var conflict = _context.Categories.Any(x => x.Name == input.Name);
                if (conflict) {
                    throw new Exception();
                }

                var category = _mapper.Map<Category>(input);

                await _context.Categories.AddAsync(category);
                await _context.SaveChangesAsync();

                return OperationResult.Succeeded(returnId: category.Id); // the API answers 201 with the new id
            }
            catch (Exception ex)
            {

                _logger.LogError(ex, "Error occurred while creating a banner.");
                return OperationResult.Failure();
            }
        }

        public async Task<OperationResult> UpdateAsync(CreateEditCategoryDto input)
        {
            try
            {
                var conflict = _context.Categories.Any(x => x.Name == input.Name);
                if (conflict)
                    throw new Exception();

                var existingCategory = await _context.Categories.FindAsync(input.Id);

                if (existingCategory == null)
                    return OperationResult.NotFound();

                // Keep the current image if a new image is not uploaded.

                _mapper.Map(input, existingCategory);

                _context.Categories.Update(existingCategory);
                await _context.SaveChangesAsync();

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
                var category = await _context.Categories.FindAsync(id);

                if (category == null)
                    return OperationResult.NotFound();

                category.IsActive = !category.IsActive;
                await _context.SaveChangesAsync();

                return OperationResult.Succeeded(
                    category.IsActive ? Global.ActivatedSuccessfully : Global.DeactivatedSuccessfully);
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
                var category = await _context.Categories.FindAsync(id);

                if (category == null)
                    return OperationResult.NotFound();

                category.IsDeleted = true;
                category.IsActive = false;

                _context.Categories.Update(category);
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
