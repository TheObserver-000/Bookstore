using Bookstore.Application.DTOs.Categories;

namespace Bookstore.Application.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetActiveAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AdminCategoryDto>> GetAllAdminAsync(CancellationToken cancellationToken = default);
    Task<AdminCategoryDto> CreateAsync(CategoryRequest request, CancellationToken cancellationToken = default);
    Task<AdminCategoryDto> UpdateAsync(int id, CategoryRequest request, CancellationToken cancellationToken = default);
    Task<AdminCategoryDto> SetActivationAsync(int id, bool isActive, CancellationToken cancellationToken = default);
}
