using Bookstore.Application.DTOs.Books;
using Bookstore.Application.DTOs.Common;
using Bookstore.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bookstore.Api.Controllers;

[ApiController]
[Route("api/v1/books")]
[AllowAnonymous]
public sealed class BooksController : ControllerBase
{
    private readonly IBookService _bookService;

    public BooksController(IBookService bookService)
    {
        _bookService = bookService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<BookSummaryDto>>> GetBooks(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken cancellationToken)
    {
        var query = new BookQuery
        {
            Search = search,
            CategoryId = categoryId,
            Page = page,
            PageSize = pageSize
        };

        return Ok(await _bookService.GetPublicBooksAsync(query, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookDetailsDto>> GetBookById(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await _bookService.GetPublicBookByIdAsync(id, cancellationToken));
    }
}
