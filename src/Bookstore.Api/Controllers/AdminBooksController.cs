using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.DTOs.Books;
using Bookstore.Application.DTOs.Common;
using Bookstore.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bookstore.Api.Controllers;

[ApiController]
[Route("api/v1/admin/books")]
[Authorize(Roles = "Admin")]
public sealed class AdminBooksController : ControllerBase
{
    private readonly IBookService _bookService;

    public AdminBooksController(IBookService bookService)
    {
        _bookService = bookService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<AdminBookDto>>> GetBooks(
        [FromQuery] string? search,
        [FromQuery] int? categoryId,
        [FromQuery] bool? includeInactive,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken cancellationToken)
    {
        var query = new BookQuery
        {
            Search = search,
            CategoryId = categoryId,
            IncludeInactive = includeInactive ?? false,
            Page = page,
            PageSize = pageSize
        };

        return Ok(await _bookService.GetAdminBooksAsync(query, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AdminBookDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await _bookService.GetAdminBookByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<AdminBookDto>> Create(
        [FromBody] CreateBookRequest request,
        CancellationToken cancellationToken)
    {
        var book = await _bookService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = book.Id }, book);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<AdminBookDto>> Update(
        int id,
        [FromBody] UpdateBookRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _bookService.UpdateAsync(id, request, cancellationToken));
    }

    [HttpPatch("{id:int}/inventory")]
    public async Task<ActionResult<AdminBookDto>> UpdateInventory(
        int id,
        [FromBody] UpdateBookInventoryRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _bookService.SetInventoryAsync(id, request.StockQuantity, cancellationToken));
    }

    [HttpPatch("{id:int}/activation")]
    public async Task<ActionResult<AdminBookDto>> UpdateActivation(
        int id,
        [FromBody] SetActivationRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _bookService.SetActivationAsync(id, request.IsActive, cancellationToken));
    }

    [HttpPost("{id:int}/cover")]
    [Consumes("multipart/form-data")]
    public async Task<ActionResult<AdminBookDto>> UploadCover(
        int id,
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null)
        {
            throw new ValidationException("file", "A cover file is required.");
        }

        await using var stream = file.OpenReadStream();
        var upload = new BookCoverUpload(file.FileName, file.ContentType, file.Length, stream);
        return Ok(await _bookService.UploadCoverAsync(id, upload, cancellationToken));
    }

    [HttpDelete("{id:int}/cover")]
    public async Task<ActionResult<AdminBookDto>> RemoveCover(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await _bookService.RemoveCoverAsync(id, cancellationToken));
    }
}
