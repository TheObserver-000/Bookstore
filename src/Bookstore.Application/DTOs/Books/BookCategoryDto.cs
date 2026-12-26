namespace Bookstore.Application.DTOs.Books;

public sealed record BookCategoryDto(int Id, string Name);

public sealed record AdminBookCategoryDto(int Id, string Name, bool IsActive);
