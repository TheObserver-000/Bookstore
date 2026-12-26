using System.ComponentModel.DataAnnotations;

namespace Bookstore.Application.DTOs.Cart;

public sealed class UpdateCartItemRequest
{
    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}
