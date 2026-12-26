using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.DTOs.Categories;
using Bookstore.Application.Interfaces;
using Bookstore.Application.Validators;
using Bookstore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Bookstore.Application.Services;

public sealed class CategoryService : ICategoryService
{
    private readonly IBookstoreDbContext _dbContext;
    private readonly ILogger<CategoryService> _logger;

    public CategoryService(IBookstoreDbContext dbContext, ILogger<CategoryService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Categories
            .AsNoTracking()
            .Where(category => category.IsActive)
            .OrderBy(category => category.Name)
            .Select(category => new CategoryDto(category.Id, category.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<AdminCategoryDto>> GetAllAdminAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Categories
            .AsNoTracking()
            .OrderBy(category => category.Name)
            .Select(category => new AdminCategoryDto(
                category.Id,
                category.Name,
                category.IsActive,
                category.CreatedAtUtc,
                category.UpdatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<AdminCategoryDto> CreateAsync(CategoryRequest request, CancellationToken cancellationToken = default)
    {
        var name = CategoryValidators.NormalizeName(request.Name);

        if (await NameExistsAsync(name, excludeId: null, cancellationToken))
        {
            throw new ConflictException("A category with this name already exists.");
        }

        var now = DateTime.UtcNow;
        var category = new Category
        {
            Name = name,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        _dbContext.Categories.Add(category);
        await SaveCategoryChangesAsync(cancellationToken);
        return MapAdminCategory(category);
    }

    public async Task<AdminCategoryDto> UpdateAsync(
        int id,
        CategoryRequest request,
        CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            throw new NotFoundException("Category was not found.");
        }

        var name = CategoryValidators.NormalizeName(request.Name);
        if (await NameExistsAsync(name, excludeId: id, cancellationToken))
        {
            throw new ConflictException("A category with this name already exists.");
        }

        category.Name = name;
        category.UpdatedAtUtc = DateTime.UtcNow;
        await SaveCategoryChangesAsync(cancellationToken);
        return MapAdminCategory(category);
    }

    public async Task<AdminCategoryDto> SetActivationAsync(
        int id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (category is null)
        {
            throw new NotFoundException("Category was not found.");
        }

        category.IsActive = isActive;
        category.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapAdminCategory(category);
    }

    private Task<bool> NameExistsAsync(string name, int? excludeId, CancellationToken cancellationToken)
    {
        var normalizedName = name.ToLower();
        return _dbContext.Categories.AnyAsync(
            category => category.Name.ToLower() == normalizedName &&
                        (!excludeId.HasValue || category.Id != excludeId.Value),
            cancellationToken);
    }

    private async Task SaveCategoryChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            _logger.LogWarning(exception, "Saving a category failed because the name is not unique.");
            throw new ConflictException("A category with this name already exists.");
        }
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        var message = exception.InnerException?.Message ?? exception.Message;
        return message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("Duplicate", StringComparison.OrdinalIgnoreCase) ||
               message.Contains("1062", StringComparison.Ordinal);
    }

    private static AdminCategoryDto MapAdminCategory(Category category)
    {
        return new AdminCategoryDto(
            category.Id,
            category.Name,
            category.IsActive,
            category.CreatedAtUtc,
            category.UpdatedAtUtc);
    }
}
