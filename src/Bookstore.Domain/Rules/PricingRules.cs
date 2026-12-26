namespace Bookstore.Domain.Rules;

public static class PricingRules
{
    public static bool IsValidPrice(decimal price) => price > 0m;

    public static bool IsValidQuantity(int quantity) => quantity > 0;

    public static decimal CalculateLineTotal(decimal unitPrice, int quantity)
    {
        if (!IsValidPrice(unitPrice))
        {
            throw new ArgumentOutOfRangeException(nameof(unitPrice), unitPrice, "Unit price must be greater than zero.");
        }

        if (!IsValidQuantity(quantity))
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity, "Quantity must be greater than zero.");
        }

        return unitPrice * quantity;
    }

    public static decimal CalculateOrderTotal(IEnumerable<decimal> lineTotals)
    {
        ArgumentNullException.ThrowIfNull(lineTotals);

        var total = 0m;
        foreach (var lineTotal in lineTotals)
        {
            if (lineTotal < 0m)
            {
                throw new ArgumentOutOfRangeException(nameof(lineTotals), lineTotal, "Line totals must be non-negative.");
            }

            total += lineTotal;
        }

        return total;
    }
}
