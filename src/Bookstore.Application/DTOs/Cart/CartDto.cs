namespace Bookstore.Application.DTOs.Cart;

public sealed record CartDto(
    IReadOnlyList<CartItemDto> Items,
    decimal TotalAmount,
    int TotalItems);
