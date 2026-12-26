namespace Bookstore.Application.DTOs.Books;

public sealed record AdminBookDto(
    int Id,
    string Title,
    string Author,
    string Description,
    decimal Price,
    AdminBookCategoryDto Category,
    int StockQuantity,
    string? CoverUrl,
    bool IsActive,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);
