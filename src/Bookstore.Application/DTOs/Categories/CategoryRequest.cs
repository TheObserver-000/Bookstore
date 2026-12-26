using System.ComponentModel.DataAnnotations;

namespace Bookstore.Application.DTOs.Categories;

public sealed class CategoryRequest
{
    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;
}
