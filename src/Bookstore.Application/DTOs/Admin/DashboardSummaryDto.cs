using Bookstore.Domain.Enums;

namespace Bookstore.Application.DTOs.Admin;

public sealed record DashboardSummaryDto(
    int TotalBooks,
    int ActiveBooks,
    int TotalCategories,
    int ActiveCategories,
    int TotalCustomers,
    int TotalOrders,
    IReadOnlyDictionary<OrderStatus, int> OrdersByStatus);
