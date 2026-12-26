using Bookstore.Application.Common.Exceptions;
using Bookstore.Domain.Enums;

namespace Bookstore.Application.Validators;

public static class OrderValidators
{
    public const int MaxNoteLength = 500;

    public static OrderStatus? ParseStatusFilter(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return null;
        }

        var trimmed = status.Trim();
        if (trimmed.Contains(',', StringComparison.Ordinal) ||
            int.TryParse(trimmed, out _) ||
            !Enum.TryParse<OrderStatus>(trimmed, ignoreCase: true, out var parsed) ||
            !Enum.IsDefined(parsed))
        {
            throw new ValidationException("status", "Invalid order status.");
        }

        return parsed;
    }

    public static string? NormalizeNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            return null;
        }

        var trimmed = note.Trim();
        if (trimmed.Length > MaxNoteLength)
        {
            throw new ValidationException("note", $"Note must be at most {MaxNoteLength} characters.");
        }

        return trimmed;
    }
}
