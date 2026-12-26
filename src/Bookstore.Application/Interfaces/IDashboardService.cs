using Bookstore.Application.DTOs.Admin;

namespace Bookstore.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);
}
