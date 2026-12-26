namespace Bookstore.Application.DTOs.Categories;

public sealed record AdminCategoryDto(
    int Id,
    string Name,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
