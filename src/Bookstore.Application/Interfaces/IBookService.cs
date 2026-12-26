using Bookstore.Application.DTOs.Books;
using Bookstore.Application.DTOs.Common;

namespace Bookstore.Application.Interfaces;

public interface IBookService
{
    Task<PagedResult<BookSummaryDto>> GetPublicBooksAsync(BookQuery query, CancellationToken cancellationToken = default);
    Task<BookDetailsDto> GetPublicBookByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<PagedResult<AdminBookDto>> GetAdminBooksAsync(BookQuery query, CancellationToken cancellationToken = default);
    Task<AdminBookDto> GetAdminBookByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<AdminBookDto> CreateAsync(CreateBookRequest request, CancellationToken cancellationToken = default);
    Task<AdminBookDto> UpdateAsync(int id, UpdateBookRequest request, CancellationToken cancellationToken = default);
    Task<AdminBookDto> SetInventoryAsync(int id, int stockQuantity, CancellationToken cancellationToken = default);
    Task<AdminBookDto> SetActivationAsync(int id, bool isActive, CancellationToken cancellationToken = default);
    Task<AdminBookDto> UploadCoverAsync(int id, BookCoverUpload upload, CancellationToken cancellationToken = default);
    Task<AdminBookDto> RemoveCoverAsync(int id, CancellationToken cancellationToken = default);
}
