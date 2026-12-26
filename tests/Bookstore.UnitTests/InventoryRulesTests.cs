using Bookstore.Domain.Rules;

namespace Bookstore.UnitTests;

public class InventoryRulesTests
{
    [Theory]
    [InlineData(10, 5, true)]
    [InlineData(10, 10, true)]
    [InlineData(10, 11, false)]
    [InlineData(0, 1, false)]
    [InlineData(-1, 1, false)]
    [InlineData(10, 0, false)]
    [InlineData(10, -1, false)]
    public void CanReduce_ValidatesStockAndQuantity(int stock, int quantity, bool expected)
    {
        Assert.Equal(expected, InventoryRules.CanReduce(stock, quantity));
    }

    [Fact]
    public void Reduce_ReturnsRemainingStock()
    {
        Assert.Equal(7, InventoryRules.Reduce(10, 3));
        Assert.Equal(0, InventoryRules.Reduce(5, 5));
    }

    [Theory]
    [InlineData(5, 6)]
    [InlineData(0, 1)]
    [InlineData(5, 0)]
    [InlineData(-1, 1)]
    public void Reduce_InsufficientStockOrInvalidQuantity_Throws(int stock, int quantity)
    {
        Assert.Throws<InvalidOperationException>(() => InventoryRules.Reduce(stock, quantity));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(10, true)]
    [InlineData(-1, false)]
    public void IsValidStock_ChecksNonNegative(int stock, bool expected)
    {
        Assert.Equal(expected, InventoryRules.IsValidStock(stock));
    }
}
