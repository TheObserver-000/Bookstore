using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.Interfaces;
using Bookstore.Application.Validators;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Bookstore.Infrastructure.Services;

public sealed class LocalBookCoverStorage : IBookCoverStorage
{
    public const string UrlPrefix = "/uploads/covers/";

    private readonly string _rootPath;
    private readonly ILogger<LocalBookCoverStorage> _logger;

    public LocalBookCoverStorage(
        IConfiguration configuration,
        IHostEnvironment environment,
        ILogger<LocalBookCoverStorage> logger)
    {
        _rootPath = ResolveRootPath(configuration, environment);
        _logger = logger;
    }

    public static string ResolveRootPath(IConfiguration configuration, IHostEnvironment environment)
    {
        var configuredPath = configuration["Storage:CoversPath"];
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            throw new InvalidOperationException("Storage:CoversPath must be configured.");
        }

        var trimmedPath = configuredPath.Trim();
        var rootPath = Path.IsPathRooted(trimmedPath)
            ? trimmedPath
            : Path.Combine(environment.ContentRootPath, trimmedPath);
        return Path.GetFullPath(rootPath);
    }

    public async Task<string> SaveAsync(
        BookCoverUpload upload,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(upload);
        ArgumentNullException.ThrowIfNull(upload.Content);

        if (upload.Length > BookCoverValidator.MaxBytes)
        {
            throw new ValidationException("file", "Cover file must be 2 MB or smaller.");
        }

        var content = await ReadContentAsync(upload.Content, cancellationToken);
        var validatedCover = BookCoverValidator.Validate(upload.FileName, upload.ContentType, content);

        var fileName = $"{Guid.NewGuid():N}{validatedCover.Extension}";
        Directory.CreateDirectory(_rootPath);
        var fullPath = Path.Combine(_rootPath, fileName);

        try
        {
            await File.WriteAllBytesAsync(fullPath, content, cancellationToken);
        }
        catch
        {
            TryDeleteFile(fullPath);
            throw;
        }

        return UrlPrefix + fileName;
    }

    public Task DeleteAsync(string coverUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(coverUrl) ||
            !coverUrl.StartsWith(UrlPrefix, StringComparison.Ordinal))
        {
            return Task.CompletedTask;
        }

        var fileName = coverUrl[UrlPrefix.Length..];
        if (fileName.Length == 0 ||
            fileName.Contains('/') ||
            fileName.Contains('\\') ||
            fileName.Contains("..") ||
            Path.GetFileName(fileName) != fileName)
        {
            return Task.CompletedTask;
        }

        var fullPath = Path.GetFullPath(Path.Combine(_rootPath, fileName));
        var rootWithSeparator = _rootPath.EndsWith(Path.DirectorySeparatorChar)
            ? _rootPath
            : _rootPath + Path.DirectorySeparatorChar;
        var pathComparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        if (!fullPath.StartsWith(rootWithSeparator, pathComparison))
        {
            return Task.CompletedTask;
        }

        try
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch (IOException exception)
        {
            _logger.LogWarning(exception, "Failed to delete a cover file.");
        }
        catch (UnauthorizedAccessException exception)
        {
            _logger.LogWarning(exception, "Failed to delete a cover file.");
        }

        return Task.CompletedTask;
    }

    private static async Task<byte[]> ReadContentAsync(Stream content, CancellationToken cancellationToken)
    {
        using var memoryStream = new MemoryStream();
        var buffer = new byte[81920];
        int bytesRead;

        while ((bytesRead = await content.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken)) > 0)
        {
            if (memoryStream.Length + bytesRead > BookCoverValidator.MaxBytes)
            {
                throw new ValidationException("file", "Cover file must be 2 MB or smaller.");
            }

            await memoryStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
        }

        return memoryStream.ToArray();
    }

    private void TryDeleteFile(string fullPath)
    {
        try
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Failed to clean up a partially written cover file.");
        }
    }
}
