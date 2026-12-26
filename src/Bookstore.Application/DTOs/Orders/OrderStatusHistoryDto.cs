using Bookstore.Domain.Enums;

namespace Bookstore.Application.DTOs.Orders;

public sealed record OrderStatusHistoryDto(
    OrderStatus? FromStatus,
    OrderStatus ToStatus,
    DateTime ChangedAtUtc,
    string ChangedBy,
    string? Note);
