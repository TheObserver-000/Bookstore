using System.ComponentModel.DataAnnotations;

namespace Bookstore.Application.DTOs.Cart;

public sealed class AddCartItemRequest
{
    [Range(1, int.MaxValue)]
    public int BookId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}
