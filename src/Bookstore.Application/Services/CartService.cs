using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.DTOs.Cart;
using Bookstore.Application.Interfaces;
using Bookstore.Application.Validators;
using Bookstore.Domain.Entities;
using Bookstore.Domain.Rules;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Bookstore.Application.Services;

public sealed class CartService : ICartService
{
    private readonly IBookstoreDbContext _dbContext;
    private readonly ILogger<CartService> _logger;

    public CartService(IBookstoreDbContext dbContext, ILogger<CartService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<CartDto> GetCartAsync(string userId, CancellationToken cancellationToken = default)
    {
        var cart = await _dbContext.Carts
            .AsNoTracking()
            .Include(item => item.Items)
            .ThenInclude(item => item.Book)
            .ThenInclude(book => book!.Category)
            .FirstOrDefaultAsync(item => item.UserId == userId, cancellationToken);

        return cart is null ? CreateEmptyCart() : MapCart(cart);
    }

    public async Task<CartDto> AddItemAsync(
        string userId,
        AddCartItemRequest request,
        CancellationToken cancellationToken = default)
    {
        CartValidators.ValidateBookId(request.BookId);
        CartValidators.ValidateQuantity(request.Quantity);

        var book = await _dbContext.Books
            .AsNoTracking()
            .Include(item => item.Category)
            .FirstOrDefaultAsync(item => item.Id == request.BookId, cancellationToken);

        if (book is null)
        {
            _logger.LogWarning(
                "Adding book {BookId} to the cart failed for user {UserId} because the book was not found.",
                request.BookId,
                userId);
            throw new NotFoundException("Book was not found.");
        }

        EnsureBookAvailable(book, userId, "add");

        var cart = await LoadCartForUpdateAsync(userId, cancellationToken);
        var now = DateTime.UtcNow;
        if (cart is null)
        {
            cart = new Cart
            {
                UserId = userId,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            _dbContext.Carts.Add(cart);
        }

        var existingItem = cart.Items.FirstOrDefault(item => item.BookId == book.Id);
        var resultingQuantity = (long)(existingItem?.Quantity ?? 0) + request.Quantity;
        if (resultingQuantity > book.StockQuantity)
        {
            _logger.LogWarning(
                "Adding book {BookId} to the cart was rejected for user {UserId}: requested resulting quantity {RequestedQuantity} exceeds stock {StockQuantity}.",
                book.Id,
                userId,
                resultingQuantity,
                book.StockQuantity);
            throw new ConflictException("Requested quantity exceeds available stock.");
        }

        if (existingItem is null)
        {
            cart.Items.Add(new CartItem
            {
                BookId = book.Id,
                Quantity = request.Quantity
            });
        }
        else
        {
            existingItem.Quantity = (int)resultingQuantity;
        }

        cart.UpdatedAtUtc = now;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetCartAsync(userId, cancellationToken);
    }

    public async Task<CartDto> SetItemQuantityAsync(
        string userId,
        int bookId,
        UpdateCartItemRequest request,
        CancellationToken cancellationToken = default)
    {
        CartValidators.ValidateQuantity(request.Quantity);

        var cart = await LoadCartForUpdateAsync(userId, cancellationToken);
        var item = cart?.Items.FirstOrDefault(cartItem => cartItem.BookId == bookId);
        if (cart is null || item is null)
        {
            _logger.LogWarning(
                "Updating book {BookId} in the cart failed for user {UserId} because the item is not in the cart.",
                bookId,
                userId);
            throw new NotFoundException("Cart item was not found.");
        }

        var book = item.Book
                   ?? await _dbContext.Books
                       .Include(bookEntity => bookEntity.Category)
                       .FirstOrDefaultAsync(bookEntity => bookEntity.Id == bookId, cancellationToken)
                   ?? throw new NotFoundException("Book was not found.");

        EnsureBookAvailable(book, userId, "update");

        if (request.Quantity > book.StockQuantity)
        {
            _logger.LogWarning(
                "Updating book {BookId} in the cart was rejected for user {UserId}: requested quantity {RequestedQuantity} exceeds stock {StockQuantity}.",
                bookId,
                userId,
                request.Quantity,
                book.StockQuantity);
            throw new ConflictException("Requested quantity exceeds available stock.");
        }

        item.Quantity = request.Quantity;
        cart.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return await GetCartAsync(userId, cancellationToken);
    }

    public async Task RemoveItemAsync(string userId, int bookId, CancellationToken cancellationToken = default)
    {
        var cart = await LoadCartForUpdateAsync(userId, cancellationToken);
        var item = cart?.Items.FirstOrDefault(cartItem => cartItem.BookId == bookId);
        if (cart is null || item is null)
        {
            _logger.LogWarning(
                "Removing book {BookId} from the cart failed for user {UserId} because the item is not in the cart.",
                bookId,
                userId);
            throw new NotFoundException("Cart item was not found.");
        }

        _dbContext.CartItems.Remove(item);
        cart.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private Task<Cart?> LoadCartForUpdateAsync(string userId, CancellationToken cancellationToken)
    {
        return _dbContext.Carts
            .Include(item => item.Items)
            .ThenInclude(item => item.Book)
            .ThenInclude(book => book!.Category)
            .FirstOrDefaultAsync(item => item.UserId == userId, cancellationToken);
    }

    private void EnsureBookAvailable(Book book, string userId, string operation)
    {
        if (book.IsActive && book.Category is not null && book.Category.IsActive)
        {
            return;
        }

        _logger.LogWarning(
            "Cart {Operation} for book {BookId} was rejected for user {UserId} because the book is unavailable.",
            operation,
            book.Id,
            userId);
        throw new ConflictException("Book is not available.");
    }

    private static CartDto CreateEmptyCart()
    {
        return new CartDto([], 0m, 0);
    }

    private static CartDto MapCart(Cart cart)
    {
        var items = cart.Items
            .OrderBy(item => item.Id)
            .Select(MapItem)
            .ToList();

        var totalAmount = PricingRules.CalculateOrderTotal(items.Select(item => item.LineTotal));
        var totalItems = items.Sum(item => item.Quantity);
        return new CartDto(items, totalAmount, totalItems);
    }

    private static CartItemDto MapItem(CartItem item)
    {
        var book = item.Book ?? throw new InvalidOperationException("Cart item book was not loaded.");
        var category = book.Category;
        var lineTotal = PricingRules.CalculateLineTotal(book.Price, item.Quantity);
        var isAvailable = book.IsActive &&
                          category is not null &&
                          category.IsActive &&
                          book.StockQuantity >= item.Quantity;

        return new CartItemDto(
            book.Id,
            book.Title,
            book.Author,
            book.CoverImagePath,
            book.Price,
            item.Quantity,
            lineTotal,
            book.StockQuantity,
            isAvailable);
    }
}
