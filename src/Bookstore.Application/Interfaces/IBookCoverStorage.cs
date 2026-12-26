namespace Bookstore.Application.Interfaces;

public sealed record BookCoverUpload(
    string FileName,
    string ContentType,
    long Length,
    Stream Content);

public interface IBookCoverStorage
{
    Task<string> SaveAsync(BookCoverUpload upload, CancellationToken cancellationToken = default);
    Task DeleteAsync(string coverUrl, CancellationToken cancellationToken = default);
}
