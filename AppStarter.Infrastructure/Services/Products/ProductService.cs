using AppStarter.Application.Dtos.Common.Pagination;
using AppStarter.Application.Dtos.Product;
using AppStarter.Application.Resources;
using AppStarter.Application.Services;
using AppStarter.Application.Services.Products;
using AppStarter.Domain.Extensions;
using AppStarter.Domain.Models;
using AppStarter.Infrastructure.DbContext;
using AutoMapper;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Linq.Dynamic.Core;

namespace AppStarter.Infrastructure.Services.Products
{
    public class ProductService: IProductService
    {
        private static readonly string[] SortableColumns = ["Name", "Description", "IsActive", "DateCreated","CategoryName"];

        private readonly ApplicationDbContext _context;
        private readonly IMapper _mapper;
        private readonly ILogger<ProductService> _logger;

        public ProductService(
            ApplicationDbContext context,
            IMapper mapper,
            ILogger<ProductService> logger)
        {
            _context = context;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<PagedResultDto<List<ProductDto>>> GetAllAsync(PagedResultRequestDto<ProductDto> input)
        {
            var keyword = input.SearchValue.Keyword?.Trim().ToLower();

            IQueryable<Product> product = _context.Products.Include(x => x.Category)
                .AsNoTracking()
                .WhereIf(!string.IsNullOrEmpty(keyword), x => x.Name.ToLower().Contains(keyword!) || x.Description.ToLower().Contains(keyword!))
                .WhereIf(input.SearchValue.IsActive != null, x => x.IsActive == input.SearchValue.IsActive);

             
            // Sorting. The column comes from the client, so it is NEVER put into the query as it is:
            // only a column from this list is used (Dynamic LINQ would run any expression it is given).
            var sortColumn = SortableColumns.FirstOrDefault(c => c.Equals(input.SortColumn, StringComparison.OrdinalIgnoreCase));
            if (input.SortColumn == "CategoryName")
                sortColumn = "Category.Name";

            if (sortColumn != null)
            {
                var sortDirection = string.Equals(input.SortColumnDirection, "desc", StringComparison.OrdinalIgnoreCase) ? "descending" : "ascending";
                product = product.OrderBy($"{sortColumn} {sortDirection} , Id");
            }
            else
            {
                product = product.OrderBy(x => x.Name);
            }

            return new PagedResultDto<List<ProductDto>>()
            {
                Data = _mapper.Map<List<ProductDto>>(await product.Skip(input.Skip).Take(input.PageSize).ToListAsync()),
                TotalCount = await product.CountAsync()
            };
        }

        public async Task<CreateEditProductDto> GetByIdOrDefaultAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return new CreateEditProductDto();

            return _mapper.Map<CreateEditProductDto>(product);
        }

        public async Task<OperationResult> CreateAsync(CreateEditProductDto input)
        {
            try
            {
                var conflict = _context.Products.Any(x => x.Name == input.Name && x.CategoryId == input.CategoryId);
                if (conflict) {
                    return OperationResult.Conflict(Global.ProductNameIsAlreadyExistInThisCategory);
                }

                var categoryIsValid =await IsCategoryValidAsync(input.CategoryId);

                if (!categoryIsValid)
                {
                    return OperationResult.Failure(Global.CategoryNotFoundOrInactive);
                }

                var product = _mapper.Map<Product>(input);

                await _context.Products.AddAsync(product);
                await _context.SaveChangesAsync();

                return OperationResult.Succeeded(returnId: product.Id); // the API answers 201 with the new id
            }
            catch (Exception ex)
            {

                _logger.LogError(ex, "A product Has the same name is Exist Please choose another name");
                return OperationResult.Failure();
            }
        }

        public async Task<OperationResult> UpdateAsync(CreateEditProductDto input)
        {
            try
            {
                var conflict = _context.Products.Any(x => x.Name == input.Name && x.Id !=input.Id && x.CategoryId == input.CategoryId );
                if (conflict)
                    return OperationResult.Conflict(Global.ProductNameIsAlreadyExistInThisCategory);

                var categoryIsValid = await IsCategoryValidAsync(input.CategoryId);
                if (!categoryIsValid)
                {
                    return OperationResult.Failure(Global.CategoryNotFoundOrInactive);
                }
                var existingproduct = await _context.Products.FindAsync(input.Id);

                if (existingproduct == null)
                    return OperationResult.NotFound();

                _mapper.Map(input, existingproduct);

                _context.Products.Update(existingproduct);
                await _context.SaveChangesAsync();

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while editing product {CategoryId}.", input.Id);
                return OperationResult.Failure();
            }
        }

        public async Task<OperationResult> ToggleActivationAsync(int id)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);

                if (product == null)
                    return OperationResult.NotFound();

                product.IsActive = !product.IsActive;
                await _context.SaveChangesAsync();

                return OperationResult.Succeeded(
                    product.IsActive ? Global.ActivatedSuccessfully : Global.DeactivatedSuccessfully);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while toggling activation for product {productId}.", id);
                return OperationResult.Failure();
            }
        }

        public async Task<OperationResult> DeleteAsync(int id)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);

                if (product == null)
                    return OperationResult.NotFound();

                product.IsDeleted = true;
                product.IsActive = false;

                _context.Products.Update(product);
                await _context.SaveChangesAsync();

                return OperationResult.Succeeded();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while deleting product {productId}.", id);
                return OperationResult.Failure();
            }
        }

        public async Task<IEnumerable<SelectListItem>> GetCategoriesAsync()
        {
            var categories = await _context.Categories.Where(x => !x.IsDeleted && x.IsActive).Select(x => new SelectListItem
            {
                Value = x.Id.ToString(),
                Text = x.Name
            }).ToListAsync();

            return categories;
        }
        private async Task<bool> IsCategoryValidAsync(int categoryId)
        {
            return await _context.Categories.AnyAsync(x => x.Id ==categoryId && x.IsActive );
        }

    }
}
