using Bookstore.Application.Common.Exceptions;

namespace Bookstore.Application.Validators;

public sealed record ValidatedBookCover(string Extension, string ContentType);

public static class BookCoverValidator
{
    public const int MaxBytes = 2 * 1024 * 1024;

    private static readonly byte[] PngSignature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static ValidatedBookCover Validate(string? fileName, string? contentType, ReadOnlySpan<byte> content)
    {
        if (content.Length == 0)
        {
            throw new ValidationException("file", "Cover file must not be empty.");
        }

        if (content.Length > MaxBytes)
        {
            throw new ValidationException("file", "Cover file must be 2 MB or smaller.");
        }

        var extension = Path.GetExtension(fileName?.Trim() ?? string.Empty).ToLowerInvariant();
        var expectedContentType = extension switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => null
        };

        if (expectedContentType is null)
        {
            throw new ValidationException("file", "Only JPEG, PNG, and WebP cover images are allowed.");
        }

        var normalizedContentType = NormalizeContentType(contentType);
        if (!string.Equals(normalizedContentType, expectedContentType, StringComparison.Ordinal))
        {
            throw new ValidationException("file", "The file extension and content type must match a JPEG, PNG, or WebP image.");
        }

        var magicMatches = expectedContentType switch
        {
            "image/jpeg" => HasJpegMagicBytes(content),
            "image/png" => content.Length >= PngSignature.Length && content[..PngSignature.Length].SequenceEqual(PngSignature),
            "image/webp" => HasWebpMagicBytes(content),
            _ => false
        };

        if (!magicMatches)
        {
            throw new ValidationException("file", "Cover file content does not match the declared image type.");
        }

        var canonicalExtension = expectedContentType switch
        {
            "image/jpeg" => ".jpg",
            "image/png" => ".png",
            "image/webp" => ".webp",
            _ => extension
        };

        return new ValidatedBookCover(canonicalExtension, expectedContentType);
    }

    private static bool HasJpegMagicBytes(ReadOnlySpan<byte> content)
        => content.Length >= 3 && content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF;

    private static bool HasWebpMagicBytes(ReadOnlySpan<byte> content)
        => content.Length >= 12 &&
           content[0] == (byte)'R' && content[1] == (byte)'I' && content[2] == (byte)'F' && content[3] == (byte)'F' &&
           content[8] == (byte)'W' && content[9] == (byte)'E' && content[10] == (byte)'B' && content[11] == (byte)'P';

    private static string NormalizeContentType(string? contentType)
    {
        var value = contentType?.Trim() ?? string.Empty;
        var separatorIndex = value.IndexOf(';');
        if (separatorIndex >= 0)
        {
            value = value[..separatorIndex];
        }

        return value.Trim().ToLowerInvariant();
    }
}
