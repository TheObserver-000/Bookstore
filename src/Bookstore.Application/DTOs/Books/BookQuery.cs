namespace Bookstore.Application.DTOs.Books;

public sealed class BookQuery
{
    public string? Search { get; init; }
    public int? CategoryId { get; init; }
    public bool IncludeInactive { get; init; }
    public int? Page { get; init; }
    public int? PageSize { get; init; }
}
