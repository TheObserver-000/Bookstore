using System.Security.Claims;
using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.DTOs.Cart;
using Bookstore.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bookstore.Api.Controllers;

[ApiController]
[Route("api/v1/cart")]
[Authorize]
public sealed class CartController : ControllerBase
{
    private readonly ICartService _cartService;

    public CartController(ICartService cartService)
    {
        _cartService = cartService;
    }

    [HttpGet]
    public async Task<ActionResult<CartDto>> GetCart(CancellationToken cancellationToken)
    {
        return Ok(await _cartService.GetCartAsync(GetUserId(), cancellationToken));
    }

    [HttpPost("items")]
    public async Task<ActionResult<CartDto>> AddItem(
        [FromBody] AddCartItemRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _cartService.AddItemAsync(GetUserId(), request, cancellationToken));
    }

    [HttpPut("items/{bookId:int}")]
    public async Task<ActionResult<CartDto>> SetItemQuantity(
        int bookId,
        [FromBody] UpdateCartItemRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _cartService.SetItemQuantityAsync(GetUserId(), bookId, request, cancellationToken));
    }

    [HttpDelete("items/{bookId:int}")]
    public async Task<IActionResult> RemoveItem(int bookId, CancellationToken cancellationToken)
    {
        await _cartService.RemoveItemAsync(GetUserId(), bookId, cancellationToken);
        return NoContent();
    }

    private string GetUserId()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            throw new UnauthorizedException("Authentication is required to access this resource.");
        }

        return userId;
    }
}
