using Bookstore.Domain.Enums;

namespace Bookstore.Application.DTOs.Admin;

public sealed record AdminOrderSummaryDto(
    int Id,
    string CustomerName,
    string CustomerEmail,
    OrderStatus Status,
    decimal TotalAmount,
    int ItemCount,
    DateTime CreatedAtUtc);
