using Bookstore.Application.Common.Exceptions;
using Bookstore.Domain.Rules;

namespace Bookstore.Application.Validators;

public sealed record ValidatedBookFields(string Title, string Author, string Description, decimal Price);

public static class BookValidators
{
    public const int MaxTitleLength = 200;
    public const int MaxAuthorLength = 150;
    public const int MaxDescriptionLength = 4000;
    public const int MaxSearchLength = 100;
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 12;
    public const int MaxPageSize = 50;
    public const decimal MaxPrice = 9999999999999999.99m;

    public static ValidatedBookFields ValidateBookFields(
        string? title,
        string? author,
        string? description,
        decimal price)
    {
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        var trimmedTitle = title?.Trim() ?? string.Empty;
        if (trimmedTitle.Length == 0)
        {
            AddError(errors, "title", "Title is required.");
        }
        else if (trimmedTitle.Length > MaxTitleLength)
        {
            AddError(errors, "title", $"Title must be at most {MaxTitleLength} characters.");
        }

        var trimmedAuthor = author?.Trim() ?? string.Empty;
        if (trimmedAuthor.Length == 0)
        {
            AddError(errors, "author", "Author is required.");
        }
        else if (trimmedAuthor.Length > MaxAuthorLength)
        {
            AddError(errors, "author", $"Author must be at most {MaxAuthorLength} characters.");
        }

        var trimmedDescription = description?.Trim() ?? string.Empty;
        if (trimmedDescription.Length == 0)
        {
            AddError(errors, "description", "Description is required.");
        }
        else if (trimmedDescription.Length > MaxDescriptionLength)
        {
            AddError(errors, "description", $"Description must be at most {MaxDescriptionLength} characters.");
        }

        if (!PricingRules.IsValidPrice(price))
        {
            AddError(errors, "price", "Price must be greater than zero.");
        }
        else if (price > MaxPrice)
        {
            AddError(errors, "price", "Price must be within the allowed range.");
        }
        else if (decimal.Round(price, 2) != price)
        {
            AddError(errors, "price", "Price must have at most 2 decimal places.");
        }

        ThrowIfErrors(errors);
        return new ValidatedBookFields(trimmedTitle, trimmedAuthor, trimmedDescription, price);
    }

    public static void ValidateStock(int stockQuantity)
    {
        if (!InventoryRules.IsValidStock(stockQuantity))
        {
            throw new ValidationException("stockQuantity", "Stock quantity must be zero or greater.");
        }
    }

    public static (int Page, int PageSize) ValidatePagination(int? page, int? pageSize)
    {
        var pageValue = page ?? DefaultPage;
        var pageSizeValue = pageSize ?? DefaultPageSize;
        var errors = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);

        if (pageValue < 1)
        {
            AddError(errors, "page", "Page must be greater than or equal to 1.");
        }

        if (pageSizeValue < 1 || pageSizeValue > MaxPageSize)
        {
            AddError(errors, "pageSize", $"Page size must be between 1 and {MaxPageSize}.");
        }

        ThrowIfErrors(errors);
        return (pageValue, pageSizeValue);
    }

    public static string? NormalizeSearch(string? search)
    {
        var trimmed = search?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        if (trimmed.Length > MaxSearchLength)
        {
            throw new ValidationException("search", $"Search must be at most {MaxSearchLength} characters.");
        }

        return trimmed;
    }

    public static int? NormalizeCategoryId(int? categoryId)
    {
        if (categoryId.HasValue && categoryId.Value <= 0)
        {
            throw new ValidationException("categoryId", "Category ID must be greater than zero.");
        }

        return categoryId;
    }

    private static void AddError(Dictionary<string, List<string>> errors, string field, string message)
    {
        if (!errors.TryGetValue(field, out var messages))
        {
            messages = [];
            errors[field] = messages;
        }

        messages.Add(message);
    }

    private static void ThrowIfErrors(Dictionary<string, List<string>> errors)
    {
        if (errors.Count == 0)
        {
            return;
        }

        throw new ValidationException(errors.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.ToArray(),
            StringComparer.OrdinalIgnoreCase));
    }
}
