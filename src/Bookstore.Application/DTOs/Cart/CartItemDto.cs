namespace Bookstore.Application.DTOs.Cart;

public sealed record CartItemDto(
    int BookId,
    string Title,
    string Author,
    string? CoverUrl,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    int StockQuantity,
    bool IsAvailable);
