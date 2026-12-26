using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.Validators;

namespace Bookstore.UnitTests;

public class CategoryValidatorsTests
{
    [Fact]
    public void NormalizeName_TrimsValidName()
    {
        Assert.Equal("رمان", CategoryValidators.NormalizeName("  رمان  "));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NormalizeName_EmptyOrWhitespace_Throws(string? name)
    {
        var exception = Assert.Throws<ValidationException>(() => CategoryValidators.NormalizeName(name));
        Assert.Contains("name", exception.Errors.Keys);
    }

    [Fact]
    public void NormalizeName_TooLong_Throws()
    {
        var exception = Assert.Throws<ValidationException>(
            () => CategoryValidators.NormalizeName(new string('ن', 101)));
        Assert.Contains("name", exception.Errors.Keys);
    }
}
