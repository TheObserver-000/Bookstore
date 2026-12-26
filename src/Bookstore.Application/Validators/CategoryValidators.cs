using Bookstore.Application.Common.Exceptions;

namespace Bookstore.Application.Validators;

public static class CategoryValidators
{
    public const int MaxNameLength = 100;

    public static string NormalizeName(string? name)
    {
        var trimmed = name?.Trim() ?? string.Empty;
        if (trimmed.Length == 0)
        {
            throw new ValidationException("name", "Category name is required.");
        }

        if (trimmed.Length > MaxNameLength)
        {
            throw new ValidationException("name", $"Category name must be at most {MaxNameLength} characters.");
        }

        return trimmed;
    }
}
