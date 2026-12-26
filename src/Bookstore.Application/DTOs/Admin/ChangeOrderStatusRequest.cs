using System.ComponentModel.DataAnnotations;
using Bookstore.Domain.Enums;

namespace Bookstore.Application.DTOs.Admin;

public sealed class ChangeOrderStatusRequest
{
    [Required]
    public OrderStatus? Status { get; set; }

    [StringLength(500)]
    public string? Note { get; set; }
}
