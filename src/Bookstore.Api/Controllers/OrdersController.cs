using System.Security.Claims;
using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.DTOs.Common;
using Bookstore.Application.DTOs.Orders;
using Bookstore.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bookstore.Api.Controllers;

[ApiController]
[Route("api/v1/orders")]
[Authorize]
public sealed class OrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public OrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpPost]
    public async Task<ActionResult<OrderDetailsDto>> Create(CancellationToken cancellationToken)
    {
        var order = await _orderService.CreateOrderAsync(GetUserId(), cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<OrderSummaryDto>>> GetOrders(
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken cancellationToken)
    {
        return Ok(await _orderService.GetOwnOrdersAsync(GetUserId(), page, pageSize, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDetailsDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _orderService.GetOwnOrderByIdAsync(GetUserId(), id, cancellationToken));
    }

    [HttpPost("{id:int}/cancel")]
    public async Task<ActionResult<OrderDetailsDto>> Cancel(int id, CancellationToken cancellationToken)
    {
        return Ok(await _orderService.CancelOwnOrderAsync(GetUserId(), id, cancellationToken));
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
