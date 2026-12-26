using Bookstore.Application.DTOs.Cart;

namespace Bookstore.Application.Interfaces;

public interface ICartService
{
    Task<CartDto> GetCartAsync(string userId, CancellationToken cancellationToken = default);
    Task<CartDto> AddItemAsync(string userId, AddCartItemRequest request, CancellationToken cancellationToken = default);
    Task<CartDto> SetItemQuantityAsync(string userId, int bookId, UpdateCartItemRequest request, CancellationToken cancellationToken = default);
    Task RemoveItemAsync(string userId, int bookId, CancellationToken cancellationToken = default);
}
