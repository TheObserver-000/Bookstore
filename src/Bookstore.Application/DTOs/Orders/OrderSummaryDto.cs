using Bookstore.Domain.Enums;

namespace Bookstore.Application.DTOs.Orders;

public sealed record OrderSummaryDto(
    int Id,
    OrderStatus Status,
    decimal TotalAmount,
    int ItemCount,
    DateTime CreatedAtUtc);
