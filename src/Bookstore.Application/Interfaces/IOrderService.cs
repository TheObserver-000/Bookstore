using Bookstore.Application.DTOs.Common;
using Bookstore.Application.DTOs.Orders;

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
}
