using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.DTOs.Books;
using Bookstore.Application.DTOs.Common;
using Bookstore.Application.Interfaces;
using Bookstore.Application.Validators;
using Bookstore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Bookstore.Application.Services;

public sealed class BookService : IBookService
{
    private readonly IBookstoreDbContext _dbContext;
    private readonly IBookCoverStorage _coverStorage;
    private readonly ILogger<BookService> _logger;

    public BookService(
        IBookstoreDbContext dbContext,
        IBookCoverStorage coverStorage,
        ILogger<BookService> logger)
    {
        _dbContext = dbContext;
        _coverStorage = coverStorage;
        _logger = logger;
    }

    public async Task<PagedResult<BookSummaryDto>> GetPublicBooksAsync(
        BookQuery query,
        CancellationToken cancellationToken = default)
    {
        var (page, pageSize) = BookValidators.ValidatePagination(query.Page, query.PageSize);
        var search = BookValidators.NormalizeSearch(query.Search);
        var categoryId = BookValidators.NormalizeCategoryId(query.CategoryId);

        var booksQuery = _dbContext.Books
            .AsNoTracking()
            .Include(book => book.Category)
            .Where(book => book.IsActive && book.Category != null && book.Category.IsActive);

        if (categoryId.HasValue)
        {
            booksQuery = booksQuery.Where(book => book.CategoryId == categoryId.Value);
        }

        if (search is not null)
        {
            booksQuery = booksQuery.Where(book => book.Title.Contains(search));
        }

        var totalCount = await booksQuery.CountAsync(cancellationToken);
        var books = await booksQuery
            .OrderByDescending(book => book.CreatedAtUtc)
            .ThenBy(book => book.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = books.Select(MapSummary).ToList();
        return CreatePagedResult(items, page, pageSize, totalCount);
    }

    public async Task<BookDetailsDto> GetPublicBookByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var book = await _dbContext.Books
            .AsNoTracking()
            .Include(item => item.Category)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (book is null || !book.IsActive || book.Category is null || !book.Category.IsActive)
        {
            throw new NotFoundException("Book was not found.");
        }

        var category = book.Category;
        return new BookDetailsDto(
            book.Id,
            book.Title,
            book.Author,
            book.Description,
            book.Price,
            book.CoverImagePath,
            new BookCategoryDto(category.Id, category.Name),
            book.StockQuantity,
            book.StockQuantity > 0);
    }

    public async Task<PagedResult<AdminBookDto>> GetAdminBooksAsync(
        BookQuery query,
        CancellationToken cancellationToken = default)
    {
        var (page, pageSize) = BookValidators.ValidatePagination(query.Page, query.PageSize);
        var search = BookValidators.NormalizeSearch(query.Search);
        var categoryId = BookValidators.NormalizeCategoryId(query.CategoryId);

        var booksQuery = _dbContext.Books
            .AsNoTracking()
            .Include(book => book.Category)
            .AsQueryable();

        if (!query.IncludeInactive)
        {
            booksQuery = booksQuery.Where(book => book.IsActive);
        }

        if (categoryId.HasValue)
        {
            booksQuery = booksQuery.Where(book => book.CategoryId == categoryId.Value);
        }

        if (search is not null)
        {
            booksQuery = booksQuery.Where(book => book.Title.Contains(search));
        }

        var totalCount = await booksQuery.CountAsync(cancellationToken);
        var books = await booksQuery
            .OrderByDescending(book => book.CreatedAtUtc)
            .ThenBy(book => book.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = books.Select(MapAdmin).ToList();
        return CreatePagedResult(items, page, pageSize, totalCount);
    }

    public async Task<AdminBookDto> GetAdminBookByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var book = await LoadAdminBookAsync(id, cancellationToken);
        return MapAdmin(book);
    }

    public async Task<AdminBookDto> CreateAsync(
        CreateBookRequest request,
        CancellationToken cancellationToken = default)
    {
        var fields = BookValidators.ValidateBookFields(
            request.Title,
            request.Author,
            request.Description,
            request.Price);
        BookValidators.ValidateStock(request.StockQuantity);

        var category = await GetActiveCategoryAsync(request.CategoryId, cancellationToken);
        var now = DateTime.UtcNow;
        var book = new Book
        {
            Title = fields.Title,
            Author = fields.Author,
            Description = fields.Description,
            Price = fields.Price,
            CategoryId = category.Id,
            Category = category,
            StockQuantity = request.StockQuantity,
            CoverImagePath = null,
            IsActive = true,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };

        _dbContext.Books.Add(book);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapAdmin(book);
    }

    public async Task<AdminBookDto> UpdateAsync(
        int id,
        UpdateBookRequest request,
        CancellationToken cancellationToken = default)
    {
        var book = await LoadAdminBookAsync(id, cancellationToken);
        var fields = BookValidators.ValidateBookFields(
            request.Title,
            request.Author,
            request.Description,
            request.Price);

        Category category;
        if (request.CategoryId == book.CategoryId)
        {
            category = book.Category
                       ?? await _dbContext.Categories.FirstOrDefaultAsync(
                           item => item.Id == request.CategoryId,
                           cancellationToken)
                       ?? throw new ValidationException("categoryId", "Category does not exist.");
        }
        else
        {
            category = await GetActiveCategoryAsync(request.CategoryId, cancellationToken);
        }

        book.Title = fields.Title;
        book.Author = fields.Author;
        book.Description = fields.Description;
        book.Price = fields.Price;
        book.CategoryId = category.Id;
        book.Category = category;
        book.UpdatedAtUtc = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapAdmin(book);
    }

    public async Task<AdminBookDto> SetInventoryAsync(
        int id,
        int stockQuantity,
        CancellationToken cancellationToken = default)
    {
        BookValidators.ValidateStock(stockQuantity);

        var book = await LoadAdminBookAsync(id, cancellationToken);
        book.StockQuantity = stockQuantity;
        book.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapAdmin(book);
    }

    public async Task<AdminBookDto> SetActivationAsync(
        int id,
        bool isActive,
        CancellationToken cancellationToken = default)
    {
        var book = await LoadAdminBookAsync(id, cancellationToken);
        book.IsActive = isActive;
        book.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return MapAdmin(book);
    }

    public async Task<AdminBookDto> UploadCoverAsync(
        int id,
        BookCoverUpload upload,
        CancellationToken cancellationToken = default)
    {
        var book = await LoadAdminBookAsync(id, cancellationToken);
        var oldCoverUrl = book.CoverImagePath;
        var newCoverUrl = await _coverStorage.SaveAsync(upload, cancellationToken);

        book.CoverImagePath = newCoverUrl;
        book.UpdatedAtUtc = DateTime.UtcNow;

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await TryDeleteCoverAsync(newCoverUrl, cancellationToken);
            throw;
        }

        if (!string.IsNullOrWhiteSpace(oldCoverUrl) &&
            !string.Equals(oldCoverUrl, newCoverUrl, StringComparison.Ordinal))
        {
            await TryDeleteCoverAsync(oldCoverUrl, cancellationToken);
        }

        return MapAdmin(book);
    }

    public async Task<AdminBookDto> RemoveCoverAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var book = await LoadAdminBookAsync(id, cancellationToken);
        var oldCoverUrl = book.CoverImagePath;
        if (string.IsNullOrWhiteSpace(oldCoverUrl))
        {
            return MapAdmin(book);
        }

        book.CoverImagePath = null;
        book.UpdatedAtUtc = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        await TryDeleteCoverAsync(oldCoverUrl, cancellationToken);
        return MapAdmin(book);
    }

    private async Task<Book> LoadAdminBookAsync(int id, CancellationToken cancellationToken)
    {
        var book = await _dbContext.Books
            .Include(item => item.Category)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        return book ?? throw new NotFoundException("Book was not found.");
    }

    private async Task<Category> GetActiveCategoryAsync(int categoryId, CancellationToken cancellationToken)
    {
        var category = await _dbContext.Categories
            .FirstOrDefaultAsync(item => item.Id == categoryId, cancellationToken);

        if (category is null)
        {
            throw new ValidationException("categoryId", "Category does not exist.");
        }

        if (!category.IsActive)
        {
            throw new ValidationException("categoryId", "Category is not active.");
        }

        return category;
    }

    private async Task TryDeleteCoverAsync(string coverUrl, CancellationToken cancellationToken)
    {
        try
        {
            await _coverStorage.DeleteAsync(coverUrl, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Failed to delete cover file '{CoverUrl}'.", coverUrl);
        }
    }

    private static PagedResult<T> CreatePagedResult<T>(
        IReadOnlyList<T> items,
        int page,
        int pageSize,
        int totalCount)
    {
        var totalPages = totalCount == 0
            ? 0
            : (int)Math.Ceiling(totalCount / (double)pageSize);
        return new PagedResult<T>(items, page, pageSize, totalCount, totalPages);
    }

    private static BookSummaryDto MapSummary(Book book)
    {
        var category = book.Category ?? throw new InvalidOperationException("Book category was not loaded.");
        return new BookSummaryDto(
            book.Id,
            book.Title,
            book.Author,
            book.Price,
            book.CoverImagePath,
            new BookCategoryDto(category.Id, category.Name),
            book.StockQuantity,
            book.StockQuantity > 0);
    }

    private static AdminBookDto MapAdmin(Book book)
    {
        var category = book.Category ?? throw new InvalidOperationException("Book category was not loaded.");
        return new AdminBookDto(
            book.Id,
            book.Title,
            book.Author,
            book.Description,
            book.Price,
            new AdminBookCategoryDto(category.Id, category.Name, category.IsActive),
            book.StockQuantity,
            book.CoverImagePath,
            book.IsActive,
            book.CreatedAtUtc,
            book.UpdatedAtUtc);
    }
}
