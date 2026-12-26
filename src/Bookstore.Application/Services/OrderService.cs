using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.DTOs.Admin;
using Bookstore.Application.DTOs.Auth;
using Bookstore.Application.DTOs.Common;
using Bookstore.Application.DTOs.Orders;
using Bookstore.Application.Interfaces;
using Bookstore.Application.Validators;
using Bookstore.Domain.Entities;
using Bookstore.Domain.Enums;
using Bookstore.Domain.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Bookstore.Application.Services;

public sealed class OrderService : IOrderService
{
    private readonly IBookstoreDbContext _dbContext;
    private readonly IAuthService _authService;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        IBookstoreDbContext dbContext,
        IAuthService authService,
        ILogger<OrderService> logger)
    {
        _dbContext = dbContext;
        _authService = authService;
        _logger = logger;
    }

    public async Task<OrderDetailsDto> CreateOrderAsync(
        string userId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _dbContext.BeginTransactionAsync(cancellationToken);

        var cart = await _dbContext.Carts
            .Include(item => item.Items)
            .ThenInclude(item => item.Book)
            .ThenInclude(book => book!.Category)
            .FirstOrDefaultAsync(item => item.UserId == userId, cancellationToken);

        if (cart is null || cart.Items.Count == 0)
        {
            throw new ValidationException("cart", "Cart is empty.");
        }

        var cartItems = cart.Items.OrderBy(item => item.Id).ToList();
        foreach (var item in cartItems)
        {
            var book = item.Book;
            if (book is null || !book.IsActive || book.Category is null || !book.Category.IsActive)
            {
                throw new ConflictException("One or more items in the cart are not available.");
            }

            if (!PricingRules.IsValidQuantity(item.Quantity) ||
                !InventoryRules.CanReduce(book.StockQuantity, item.Quantity))
            {
                throw new ConflictException("One or more items in the cart do not have sufficient stock.");
            }
        }

        var now = DateTime.UtcNow;
        var orderItems = cartItems.Select(item =>
        {
            var book = item.Book!;
            var lineTotal = PricingRules.CalculateLineTotal(book.Price, item.Quantity);
            return new OrderItem
            {
                BookId = book.Id,
                BookTitle = book.Title,
                UnitPrice = book.Price,
                Quantity = item.Quantity,
                LineTotal = lineTotal
            };
        }).ToList();

        var order = new Order
        {
            UserId = userId,
            Status = OrderStatus.Pending,
            TotalAmount = PricingRules.CalculateOrderTotal(orderItems.Select(item => item.LineTotal)),
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        foreach (var orderItem in orderItems)
        {
            order.Items.Add(orderItem);
        }

        order.StatusHistory.Add(new OrderStatusHistory
        {
            FromStatus = null,
            ToStatus = OrderStatus.Pending,
            ChangedByUserId = userId,
            ChangedAtUtc = now,
            Note = null
        });

        foreach (var item in cartItems)
        {
            var quantity = item.Quantity;
            var affectedRows = await _dbContext.Books
                .Where(book => book.Id == item.BookId && book.StockQuantity >= quantity)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        book => book.StockQuantity,
                        book => book.StockQuantity - quantity),
                    cancellationToken);

            if (affectedRows != 1)
            {
                throw new ConflictException("One or more items in the cart no longer have sufficient stock.");
            }
        }

        _dbContext.Orders.Add(order);
        _dbContext.CartItems.RemoveRange(cartItems);
        cart.UpdatedAtUtc = now;

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Order {OrderId} created for user {UserId} with status {Status} and total {TotalAmount}.",
            order.Id,
            userId,
            order.Status,
            order.TotalAmount);

        return await GetOwnOrderDetailsAsync(userId, order.Id, cancellationToken);
    }

    public async Task<PagedResult<OrderSummaryDto>> GetOwnOrdersAsync(
        string userId,
        int? page,
        int? pageSize,
        CancellationToken cancellationToken = default)
    {
        var (pageValue, pageSizeValue) = BookValidators.ValidatePagination(page, pageSize);

        var query = _dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .Where(order => order.UserId == userId);

        var totalCount = await query.CountAsync(cancellationToken);
        var orders = await query
            .OrderByDescending(order => order.CreatedAtUtc)
            .ThenByDescending(order => order.Id)
            .Skip((pageValue - 1) * pageSizeValue)
            .Take(pageSizeValue)
            .ToListAsync(cancellationToken);

        var items = orders
            .Select(order => new OrderSummaryDto(
                order.Id,
                order.Status,
                order.TotalAmount,
                order.Items.Sum(item => item.Quantity),
                order.CreatedAtUtc))
            .ToList();

        return CreatePagedResult(items, pageValue, pageSizeValue, totalCount);
    }

    public Task<OrderDetailsDto> GetOwnOrderByIdAsync(
        string userId,
        int orderId,
        CancellationToken cancellationToken = default)
    {
        return GetOwnOrderDetailsAsync(userId, orderId, cancellationToken);
    }

    public async Task<OrderDetailsDto> CancelOwnOrderAsync(
        string userId,
        int orderId,
        CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders
            .AsNoTracking()
            .Include(item => item.Items)
            .FirstOrDefaultAsync(
                item => item.Id == orderId && item.UserId == userId,
                cancellationToken);

        if (order is null)
        {
            throw new NotFoundException("Order was not found.");
        }

        if (!OrderStatusRules.CanCustomerCancel(order.Status) ||
            !OrderStatusRules.CanTransition(order.Status, OrderStatus.Cancelled))
        {
            throw new ConflictException("Order cannot be cancelled in its current status.");
        }

        await TransitionStatusAsync(order, OrderStatus.Cancelled, userId, note: null, cancellationToken);
        return await GetOwnOrderDetailsAsync(userId, orderId, cancellationToken);
    }

    public async Task<PagedResult<AdminOrderSummaryDto>> GetAdminOrdersAsync(
        OrderStatus? status,
        int? page,
        int? pageSize,
        CancellationToken cancellationToken = default)
    {
        if (status.HasValue && !Enum.IsDefined(status.Value))
        {
            throw new ValidationException("status", "Invalid order status.");
        }

        var (pageValue, pageSizeValue) = BookValidators.ValidatePagination(page, pageSize);

        var query = _dbContext.Orders
            .AsNoTracking()
            .Include(order => order.Items)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(order => order.Status == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var orders = await query
            .OrderByDescending(order => order.CreatedAtUtc)
            .ThenByDescending(order => order.Id)
            .Skip((pageValue - 1) * pageSizeValue)
            .Take(pageSizeValue)
            .ToListAsync(cancellationToken);

        var users = await _authService.GetUsersAsync(
            orders.Select(order => order.UserId),
            cancellationToken);

        var items = orders
            .Select(order =>
            {
                users.TryGetValue(order.UserId, out var customer);
                return new AdminOrderSummaryDto(
                    order.Id,
                    GetDisplayName(order.UserId, customer),
                    customer?.Email ?? string.Empty,
                    order.Status,
                    order.TotalAmount,
                    order.Items.Sum(item => item.Quantity),
                    order.CreatedAtUtc);
            })
            .ToList();

        return CreatePagedResult(items, pageValue, pageSizeValue, totalCount);
    }

    public async Task<AdminOrderDetailsDto> GetAdminOrderByIdAsync(
        int orderId,
        CancellationToken cancellationToken = default)
    {
        var order = await _dbContext.Orders
            .AsNoTracking()
            .Include(item => item.Items)
            .ThenInclude(item => item.Book)
            .Include(item => item.StatusHistory)
            .FirstOrDefaultAsync(item => item.Id == orderId, cancellationToken);

        if (order is null)
        {
            throw new NotFoundException("Order was not found.");
        }

        return await MapAdminDetailsAsync(order, cancellationToken);
    }

    public async Task<AdminOrderDetailsDto> ChangeOrderStatusAsync(
        string adminUserId,
        int orderId,
        OrderStatus newStatus,
        string? note,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(newStatus))
        {
            throw new ValidationException("status", "Invalid order status.");
        }

        var normalizedNote = OrderValidators.NormalizeNote(note);

        var order = await _dbContext.Orders
            .AsNoTracking()
            .Include(item => item.Items)
            .FirstOrDefaultAsync(item => item.Id == orderId, cancellationToken);

        if (order is null)
        {
            throw new NotFoundException("Order was not found.");
        }

        if (newStatus == OrderStatus.Cancelled)
        {
            if (!OrderStatusRules.CanAdminCancel(order.Status) ||
                !OrderStatusRules.CanTransition(order.Status, newStatus))
            {
                throw new ConflictException("Order cannot be cancelled in its current status.");
            }
        }
        else if (!OrderStatusRules.CanTransition(order.Status, newStatus))
        {
            throw new ConflictException($"Order cannot transition from {order.Status} to {newStatus}.");
        }

        await TransitionStatusAsync(order, newStatus, adminUserId, normalizedNote, cancellationToken);
        return await GetAdminOrderByIdAsync(orderId, cancellationToken);
    }

    private async Task<OrderDetailsDto> GetOwnOrderDetailsAsync(
        string userId,
        int orderId,
        CancellationToken cancellationToken)
    {
        var order = await _dbContext.Orders
            .AsNoTracking()
            .Include(item => item.Items)
            .ThenInclude(item => item.Book)
            .Include(item => item.StatusHistory)
            .FirstOrDefaultAsync(
                item => item.Id == orderId && item.UserId == userId,
                cancellationToken);

        if (order is null)
        {
            throw new NotFoundException("Order was not found.");
        }

        return await MapDetailsAsync(order, cancellationToken);
    }

    private async Task TransitionStatusAsync(
        Order order,
        OrderStatus newStatus,
        string actorUserId,
        string? note,
        CancellationToken cancellationToken)
    {
        var expectedStatus = order.Status;
        var now = DateTime.UtcNow;

        await using var transaction = await _dbContext.BeginTransactionAsync(cancellationToken);

        var affectedRows = await _dbContext.Orders
            .Where(item => item.Id == order.Id && item.Status == expectedStatus)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.Status, newStatus)
                    .SetProperty(item => item.UpdatedAtUtc, now),
                cancellationToken);

        if (affectedRows != 1)
        {
            throw new ConflictException("Order status changed concurrently. Please reload the order and try again.");
        }

        if (newStatus == OrderStatus.Cancelled)
        {
            foreach (var item in order.Items)
            {
                var quantity = item.Quantity;
                await _dbContext.Books
                    .Where(book => book.Id == item.BookId)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            book => book.StockQuantity,
                            book => book.StockQuantity + quantity),
                        cancellationToken);
            }
        }

        _dbContext.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.Id,
            FromStatus = expectedStatus,
            ToStatus = newStatus,
            ChangedByUserId = actorUserId,
            ChangedAtUtc = now,
            Note = note
        });

        await _dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        _logger.LogInformation(
            "Order {OrderId} status changed from {FromStatus} to {ToStatus} by user {UserId}.",
            order.Id,
            expectedStatus,
            newStatus,
            actorUserId);
    }

    private async Task<OrderDetailsDto> MapDetailsAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        var actorIds = order.StatusHistory
            .Select(history => history.ChangedByUserId)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var users = await _authService.GetUsersAsync(actorIds, cancellationToken);
        var changedBy = BuildDisplayNames(actorIds, users);

        return new OrderDetailsDto(
            order.Id,
            order.Status,
            order.TotalAmount,
            order.CreatedAtUtc,
            order.UpdatedAtUtc,
            MapItems(order),
            MapHistory(order, changedBy));
    }

    private async Task<AdminOrderDetailsDto> MapAdminDetailsAsync(
        Order order,
        CancellationToken cancellationToken)
    {
        var userIds = new List<string> { order.UserId };
        userIds.AddRange(order.StatusHistory.Select(entry => entry.ChangedByUserId));

        var users = await _authService.GetUsersAsync(userIds, cancellationToken);
        users.TryGetValue(order.UserId, out var customer);

        var changedBy = BuildDisplayNames(userIds, users);
        var customerDto = new AdminOrderCustomerDto(
            order.UserId,
            GetDisplayName(order.UserId, customer),
            customer?.Email ?? string.Empty);

        return new AdminOrderDetailsDto(
            order.Id,
            customerDto,
            order.Status,
            order.TotalAmount,
            order.CreatedAtUtc,
            order.UpdatedAtUtc,
            MapItems(order),
            MapHistory(order, changedBy));
    }

    private static List<OrderItemDto> MapItems(Order order)
    {
        return order.Items
            .OrderBy(item => item.Id)
            .Select(item => new OrderItemDto(
                item.BookId,
                item.BookTitle,
                item.UnitPrice,
                item.Quantity,
                item.LineTotal,
                item.Book?.CoverImagePath))
            .ToList();
    }

    private static List<OrderStatusHistoryDto> MapHistory(
        Order order,
        IReadOnlyDictionary<string, string> displayNames)
    {
        return order.StatusHistory
            .OrderBy(entry => entry.ChangedAtUtc)
            .ThenBy(entry => entry.Id)
            .Select(entry => new OrderStatusHistoryDto(
                entry.FromStatus,
                entry.ToStatus,
                entry.ChangedAtUtc,
                displayNames.TryGetValue(entry.ChangedByUserId, out var name)
                    ? name
                    : entry.ChangedByUserId,
                entry.Note))
            .ToList();
    }

    private static Dictionary<string, string> BuildDisplayNames(
        IEnumerable<string> userIds,
        IReadOnlyDictionary<string, UserDto> users)
    {
        return userIds
            .Distinct(StringComparer.Ordinal)
            .ToDictionary(
                userId => userId,
                userId =>
                {
                    users.TryGetValue(userId, out var user);
                    return GetDisplayName(userId, user);
                },
                StringComparer.Ordinal);
    }

    private static string GetDisplayName(string userId, UserDto? user)
    {
        if (!string.IsNullOrWhiteSpace(user?.FullName))
        {
            return user!.FullName;
        }

        if (!string.IsNullOrWhiteSpace(user?.Email))
        {
            return user!.Email;
        }

        return userId;
    }

    private static PagedResult<T> CreatePagedResult<T>(
        IReadOnlyList<T> items,
        int page,
        int pageSize,
        int totalCount)
    {
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResult<T>(items, page, pageSize, totalCount, totalPages);
    }
}
