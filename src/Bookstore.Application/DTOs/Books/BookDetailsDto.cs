namespace Bookstore.Application.DTOs.Books;

public sealed record BookDetailsDto(
    int Id,
    string Title,
    string Author,
    string Description,
    decimal Price,
    string? CoverUrl,
    BookCategoryDto Category,
    int StockQuantity,
    bool IsAvailable);
