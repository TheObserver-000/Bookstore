using Bookstore.Domain.Enums;

namespace Bookstore.Application.DTOs.Orders;

public sealed record OrderDetailsDto(
    int Id,
    OrderStatus Status,
    decimal TotalAmount,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<OrderItemDto> Items,
    IReadOnlyList<OrderStatusHistoryDto> StatusHistory);
