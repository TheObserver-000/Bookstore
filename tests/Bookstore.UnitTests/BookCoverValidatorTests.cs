using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.Validators;

namespace Bookstore.UnitTests;

public class BookCoverValidatorTests
{
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46];
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];
    private static readonly byte[] Webp =
    [
        (byte)'R', (byte)'I', (byte)'F', (byte)'F',
        0x00, 0x00, 0x00, 0x00,
        (byte)'W', (byte)'E', (byte)'B', (byte)'P',
        0x56, 0x50, 0x38, 0x20
    ];

    [Fact]
    public void Validate_JpegPngWebp_ReturnCanonicalExtensionAndContentType()
    {
        var jpeg = BookCoverValidator.Validate("cover.jpeg", "image/jpeg", Jpeg);
        Assert.Equal(".jpg", jpeg.Extension);
        Assert.Equal("image/jpeg", jpeg.ContentType);

        var png = BookCoverValidator.Validate("cover.png", "image/png; charset=binary", Png);
        Assert.Equal(".png", png.Extension);
        Assert.Equal("image/png", png.ContentType);

        var webp = BookCoverValidator.Validate("cover.webp", "image/webp", Webp);
        Assert.Equal(".webp", webp.Extension);
        Assert.Equal("image/webp", webp.ContentType);
    }

    [Fact]
    public void Validate_EmptyFile_IsRejected()
    {
        var exception = Assert.Throws<ValidationException>(
            () => BookCoverValidator.Validate("cover.png", "image/png", []));
        Assert.Contains("file", exception.Errors.Keys);
    }

    [Fact]
    public void Validate_OversizedFile_IsRejected()
    {
        var content = new byte[BookCoverValidator.MaxBytes + 1];
        Array.Copy(Png, content, Png.Length);

        var exception = Assert.Throws<ValidationException>(
            () => BookCoverValidator.Validate("cover.png", "image/png", content));
        Assert.Contains("file", exception.Errors.Keys);
    }

    [Theory]
    [InlineData("cover.gif", "image/png")]
    [InlineData("cover.txt", "text/plain")]
    [InlineData("cover", "image/png")]
    public void Validate_UnsupportedExtensionOrType_IsRejected(string fileName, string contentType)
    {
        var exception = Assert.Throws<ValidationException>(
            () => BookCoverValidator.Validate(fileName, contentType, Png));
        Assert.Contains("file", exception.Errors.Keys);
    }

    [Theory]
    [InlineData("cover.png", "image/jpeg")]
    [InlineData("cover.jpg", "image/png")]
    [InlineData("cover.webp", "image/jpeg")]
    public void Validate_MismatchedExtensionAndContentType_IsRejected(string fileName, string contentType)
    {
        var exception = Assert.Throws<ValidationException>(
            () => BookCoverValidator.Validate(fileName, contentType, Png));
        Assert.Contains("file", exception.Errors.Keys);
    }

    [Fact]
    public void Validate_ContentNotMatchingMagicBytes_IsRejected()
    {
        var exception = Assert.Throws<ValidationException>(
            () => BookCoverValidator.Validate("cover.jpg", "image/jpeg", "not-an-image"u8));
        Assert.Contains("file", exception.Errors.Keys);

        var pngException = Assert.Throws<ValidationException>(
            () => BookCoverValidator.Validate("cover.png", "image/png", Jpeg));
        Assert.Contains("file", pngException.Errors.Keys);

        var webpException = Assert.Throws<ValidationException>(
            () => BookCoverValidator.Validate("cover.webp", "image/webp", "RIFF0000NOPE"u8));
        Assert.Contains("file", webpException.Errors.Keys);
    }
}
