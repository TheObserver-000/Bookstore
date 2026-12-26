using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.Validators;

namespace Bookstore.UnitTests;

public class CartValidatorsTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(int.MaxValue)]
    public void ValidateQuantity_PositiveValues_AreValid(int quantity)
    {
        CartValidators.ValidateQuantity(quantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void ValidateQuantity_NonPositiveValues_AreRejected(int quantity)
    {
        var exception = Assert.Throws<ValidationException>(() => CartValidators.ValidateQuantity(quantity));
        Assert.Contains("quantity", exception.Errors.Keys);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(10)]
    public void ValidateBookId_PositiveValues_AreValid(int bookId)
    {
        CartValidators.ValidateBookId(bookId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void ValidateBookId_NonPositiveValues_AreRejected(int bookId)
    {
        var exception = Assert.Throws<ValidationException>(() => CartValidators.ValidateBookId(bookId));
        Assert.Contains("bookId", exception.Errors.Keys);
    }
}
