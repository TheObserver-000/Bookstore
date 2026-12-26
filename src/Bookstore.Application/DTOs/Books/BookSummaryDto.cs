namespace Bookstore.Application.DTOs.Books;

public sealed record BookSummaryDto(
    int Id,
    string Title,
    string Author,
    decimal Price,
    string? CoverUrl,
    BookCategoryDto Category,
    int StockQuantity,
    bool IsAvailable);
