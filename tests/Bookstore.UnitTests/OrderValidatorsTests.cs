using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.Validators;
using Bookstore.Domain.Enums;

namespace Bookstore.UnitTests;

public class OrderValidatorsTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("Pending", OrderStatus.Pending)]
    [InlineData("pending", OrderStatus.Pending)]
    [InlineData(" Confirmed ", OrderStatus.Confirmed)]
    [InlineData("Shipped", OrderStatus.Shipped)]
    [InlineData("Delivered", OrderStatus.Delivered)]
    [InlineData("Cancelled", OrderStatus.Cancelled)]
    public void ParseStatusFilter_ReturnsExpectedStatus(string? input, OrderStatus? expected)
    {
        Assert.Equal(expected, OrderValidators.ParseStatusFilter(input));
    }

    [Theory]
    [InlineData("Unknown")]
    [InlineData("1")]
    [InlineData("-1")]
    [InlineData("Pending,Confirmed")]
    public void ParseStatusFilter_RejectsInvalidValues(string input)
    {
        var exception = Assert.Throws<ValidationException>(() => OrderValidators.ParseStatusFilter(input));
        Assert.True(exception.Errors.ContainsKey("status"));
    }

    [Fact]
    public void NormalizeNote_TrimsAndHandlesEmptyValues()
    {
        Assert.Null(OrderValidators.NormalizeNote(null));
        Assert.Null(OrderValidators.NormalizeNote(""));
        Assert.Null(OrderValidators.NormalizeNote("   "));
        Assert.Equal("یادداشت", OrderValidators.NormalizeNote("  یادداشت  "));
    }

    [Fact]
    public void NormalizeNote_RejectsNotesLongerThanLimit()
    {
        var exception = Assert.Throws<ValidationException>(
            () => OrderValidators.NormalizeNote(new string('ن', OrderValidators.MaxNoteLength + 1)));
        Assert.True(exception.Errors.ContainsKey("note"));
    }

    [Fact]
    public void NormalizeNote_AllowsMaximumLength()
    {
        var note = new string('ن', OrderValidators.MaxNoteLength);
        Assert.Equal(note, OrderValidators.NormalizeNote(note));
    }
}
