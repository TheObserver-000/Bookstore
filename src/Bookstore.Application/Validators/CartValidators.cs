using Bookstore.Application.Common.Exceptions;
using Bookstore.Domain.Rules;

namespace Bookstore.Application.Validators;

public static class CartValidators
{
    public static void ValidateQuantity(int quantity)
    {
        if (!PricingRules.IsValidQuantity(quantity))
        {
            throw new ValidationException("quantity", "Quantity must be greater than zero.");
        }
    }

    public static void ValidateBookId(int bookId)
    {
        if (bookId <= 0)
        {
            throw new ValidationException("bookId", "Book ID must be greater than zero.");
        }
    }
}
