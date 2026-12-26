using System.ComponentModel.DataAnnotations;

namespace Bookstore.Application.DTOs.Books;

public sealed class UpdateBookInventoryRequest
{
    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }
}
