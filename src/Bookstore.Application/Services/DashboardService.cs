using Bookstore.Application.DTOs.Admin;
using Bookstore.Application.Interfaces;
using Bookstore.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Bookstore.Application.Services;

public sealed class DashboardService : IDashboardService
{
    private const string CustomerRole = "Customer";

    private readonly IBookstoreDbContext _dbContext;
    private readonly IAuthService _authService;

    public DashboardService(IBookstoreDbContext dbContext, IAuthService authService)
    {
        _dbContext = dbContext;
        _authService = authService;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var totalBooks = await _dbContext.Books.CountAsync(cancellationToken);
        var activeBooks = await _dbContext.Books.CountAsync(book => book.IsActive, cancellationToken);
        var totalCategories = await _dbContext.Categories.CountAsync(cancellationToken);
        var activeCategories = await _dbContext.Categories
            .CountAsync(category => category.IsActive, cancellationToken);
        var totalCustomers = await _authService.CountUsersInRoleAsync(CustomerRole, cancellationToken);
        var totalOrders = await _dbContext.Orders.CountAsync(cancellationToken);

        var countsByStatus = await _dbContext.Orders
            .AsNoTracking()
            .GroupBy(order => order.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToListAsync(cancellationToken);

        var ordersByStatus = Enum.GetValues<OrderStatus>()
            .ToDictionary(status => status, _ => 0);

        foreach (var entry in countsByStatus)
        {
            ordersByStatus[entry.Status] = entry.Count;
        }

        return new DashboardSummaryDto(
            totalBooks,
            activeBooks,
            totalCategories,
            activeCategories,
            totalCustomers,
            totalOrders,
            ordersByStatus);
    }
}
