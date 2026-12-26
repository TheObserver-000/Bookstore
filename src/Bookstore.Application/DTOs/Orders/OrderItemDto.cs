namespace Bookstore.Application.DTOs.Orders;

public sealed record OrderItemDto(
    int BookId,
    string BookTitle,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    string? CoverUrl);
