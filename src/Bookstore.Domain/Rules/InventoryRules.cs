namespace Bookstore.Domain.Rules;

public static class InventoryRules
{
    public static bool IsValidStock(int stockQuantity) => stockQuantity >= 0;

    public static bool CanReduce(int stockQuantity, int quantity)
        => IsValidStock(stockQuantity) && quantity > 0 && stockQuantity >= quantity;

    public static int Reduce(int stockQuantity, int quantity)
    {
        if (!CanReduce(stockQuantity, quantity))
        {
            throw new InvalidOperationException("Cannot reduce stock: insufficient stock or invalid quantity.");
        }

        return stockQuantity - quantity;
    }
}
