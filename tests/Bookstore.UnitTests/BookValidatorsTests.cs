using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.Validators;

namespace Bookstore.UnitTests;

public class BookValidatorsTests
{
    [Fact]
    public void ValidateBookFields_TrimsValues_AndReturnsValidatedFields()
    {
        var fields = BookValidators.ValidateBookFields(
            "  کلیدر  ",
            "  محمود دولت‌آبادی  ",
            "  توضیحات کتاب  ",
            450000.50m);

        Assert.Equal("کلیدر", fields.Title);
        Assert.Equal("محمود دولت‌آبادی", fields.Author);
        Assert.Equal("توضیحات کتاب", fields.Description);
        Assert.Equal(450000.50m, fields.Price);
    }

    [Fact]
    public void ValidateBookFields_InvalidLengthsAndPrice_CollectAllErrors()
    {
        var exception = Assert.Throws<ValidationException>(() => BookValidators.ValidateBookFields(
            new string('t', 201),
            new string('a', 151),
            new string('d', 4001),
            0m));

        Assert.Contains("title", exception.Errors.Keys);
        Assert.Contains("author", exception.Errors.Keys);
        Assert.Contains("description", exception.Errors.Keys);
        Assert.Contains("price", exception.Errors.Keys);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ValidateBookFields_EmptyTitleAuthorDescription_AreRejected(string value)
    {
        var exception = Assert.Throws<ValidationException>(() => BookValidators.ValidateBookFields(
            value,
            value,
            value,
            1000m));

        Assert.Contains("title", exception.Errors.Keys);
        Assert.Contains("author", exception.Errors.Keys);
        Assert.Contains("description", exception.Errors.Keys);
    }

    [Fact]
    public void ValidateBookFields_PriceAboveDecimalRange_IsRejected()
    {
        var exception = Assert.Throws<ValidationException>(() => BookValidators.ValidateBookFields(
            "عنوان",
            "نویسنده",
            "توضیحات",
            BookValidators.MaxPrice + 1m));

        Assert.Contains("price", exception.Errors.Keys);
    }

    [Fact]
    public void ValidateBookFields_PriceWithMoreThanTwoDecimals_IsRejected()
    {
        var exception = Assert.Throws<ValidationException>(() => BookValidators.ValidateBookFields(
            "عنوان",
            "نویسنده",
            "توضیحات",
            100.123m));

        Assert.Contains("price", exception.Errors.Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(15)]
    [InlineData(int.MaxValue)]
    public void ValidateStock_NonNegativeValues_AreValid(int stockQuantity)
    {
        BookValidators.ValidateStock(stockQuantity);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(int.MinValue)]
    public void ValidateStock_NegativeValues_AreRejected(int stockQuantity)
    {
        var exception = Assert.Throws<ValidationException>(() => BookValidators.ValidateStock(stockQuantity));
        Assert.Contains("stockQuantity", exception.Errors.Keys);
    }

    [Fact]
    public void ValidatePagination_DefaultsAndBoundaries_Work()
    {
        Assert.Equal((1, 12), BookValidators.ValidatePagination(null, null));
        Assert.Equal((2, 50), BookValidators.ValidatePagination(2, 50));
    }

    [Theory]
    [InlineData(0, 12, "page")]
    [InlineData(-1, 12, "page")]
    [InlineData(1, 0, "pageSize")]
    [InlineData(1, -5, "pageSize")]
    [InlineData(1, 51, "pageSize")]
    public void ValidatePagination_InvalidValues_AreRejected(int page, int pageSize, string expectedKey)
    {
        var exception = Assert.Throws<ValidationException>(() => BookValidators.ValidatePagination(page, pageSize));
        Assert.Contains(expectedKey, exception.Errors.Keys);
    }

    [Fact]
    public void ValidatePagination_BothInvalid_CollectsBothErrors()
    {
        var exception = Assert.Throws<ValidationException>(() => BookValidators.ValidatePagination(0, 100));

        Assert.Contains("page", exception.Errors.Keys);
        Assert.Contains("pageSize", exception.Errors.Keys);
    }

    [Fact]
    public void NormalizeSearch_TrimsAndRejectsTooLongSearch()
    {
        Assert.Null(BookValidators.NormalizeSearch(null));
        Assert.Null(BookValidators.NormalizeSearch("   "));
        Assert.Equal("کلی", BookValidators.NormalizeSearch("  کلی  "));

        var exception = Assert.Throws<ValidationException>(
            () => BookValidators.NormalizeSearch(new string('x', 101)));
        Assert.Contains("search", exception.Errors.Keys);
    }

    [Fact]
    public void NormalizeCategoryId_RejectsNonPositiveValues()
    {
        Assert.Null(BookValidators.NormalizeCategoryId(null));
        Assert.Equal(5, BookValidators.NormalizeCategoryId(5));

        var exception = Assert.Throws<ValidationException>(() => BookValidators.NormalizeCategoryId(0));
        Assert.Contains("categoryId", exception.Errors.Keys);

        var negative = Assert.Throws<ValidationException>(() => BookValidators.NormalizeCategoryId(-1));
        Assert.Contains("categoryId", negative.Errors.Keys);
    }
}
