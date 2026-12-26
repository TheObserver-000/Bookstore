using Bookstore.Application.DTOs.Orders;
using Bookstore.Domain.Enums;

namespace Bookstore.Application.DTOs.Admin;

public sealed record AdminOrderDetailsDto(
    int Id,
    AdminOrderCustomerDto Customer,
    OrderStatus Status,
    decimal TotalAmount,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc,
    IReadOnlyList<OrderItemDto> Items,
    IReadOnlyList<OrderStatusHistoryDto> StatusHistory);
