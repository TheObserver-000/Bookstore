using Bookstore.Domain.Rules;

namespace Bookstore.UnitTests;

public class PricingRulesTests
{
    [Theory]
    [InlineData(120000, 3, 360000)]
    [InlineData(450000, 1, 450000)]
    [InlineData(123456.78, 2, 246913.56)]
    [InlineData(0.10, 3, 0.30)]
    public void CalculateLineTotal_MultipliesUsingDecimal(decimal unitPrice, int quantity, decimal expected)
    {
        Assert.Equal(expected, PricingRules.CalculateLineTotal(unitPrice, quantity));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-1000)]
    public void CalculateLineTotal_InvalidPrice_Throws(decimal unitPrice)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PricingRules.CalculateLineTotal(unitPrice, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-10)]
    public void CalculateLineTotal_InvalidQuantity_Throws(int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PricingRules.CalculateLineTotal(1000, quantity));
    }

    [Fact]
    public void CalculateOrderTotal_SumsLineTotals()
    {
        var total = PricingRules.CalculateOrderTotal([360000m, 280000m, 150000.50m]);

        Assert.Equal(790000.50m, total);
    }

    [Fact]
    public void CalculateOrderTotal_Empty_ReturnsZero()
    {
        Assert.Equal(0m, PricingRules.CalculateOrderTotal([]));
    }

    [Fact]
    public void CalculateOrderTotal_NegativeLineTotal_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PricingRules.CalculateOrderTotal([100m, -1m]));
    }

    [Fact]
    public void CalculateOrderTotal_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => PricingRules.CalculateOrderTotal(null!));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(100000, true)]
    [InlineData(0, false)]
    [InlineData(-0.01, false)]
    public void IsValidPrice_ValidatesPositiveValue(decimal price, bool expected)
    {
        Assert.Equal(expected, PricingRules.IsValidPrice(price));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(50, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public void IsValidQuantity_ValidatesPositiveValue(int quantity, bool expected)
    {
        Assert.Equal(expected, PricingRules.IsValidQuantity(quantity));
    }
}
