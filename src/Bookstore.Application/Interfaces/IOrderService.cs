using Bookstore.Application.DTOs.Admin;
using Bookstore.Application.DTOs.Common;
using Bookstore.Application.DTOs.Orders;
using Bookstore.Domain.Enums;

namespace Bookstore.Application.Interfaces;

public interface IOrderService
{
    Task<OrderDetailsDto> CreateOrderAsync(string userId, CancellationToken cancellationToken = default);
    Task<PagedResult<OrderSummaryDto>> GetOwnOrdersAsync(
        string userId,
        int? page,
        int? pageSize,
        CancellationToken cancellationToken = default);
    Task<OrderDetailsDto> GetOwnOrderByIdAsync(
        string userId,
        int orderId,
        CancellationToken cancellationToken = default);
    Task<OrderDetailsDto> CancelOwnOrderAsync(
        string userId,
        int orderId,
        CancellationToken cancellationToken = default);
    Task<PagedResult<AdminOrderSummaryDto>> GetAdminOrdersAsync(
        OrderStatus? status,
        int? page,
        int? pageSize,
        CancellationToken cancellationToken = default);
    Task<AdminOrderDetailsDto> GetAdminOrderByIdAsync(
        int orderId,
        CancellationToken cancellationToken = default);
    Task<AdminOrderDetailsDto> ChangeOrderStatusAsync(
        string adminUserId,
        int orderId,
        OrderStatus newStatus,
        string? note,
        CancellationToken cancellationToken = default);
}
