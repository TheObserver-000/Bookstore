using System.Security.Claims;
using Bookstore.Application.Common.Exceptions;
using Bookstore.Application.DTOs.Admin;
using Bookstore.Application.DTOs.Common;
using Bookstore.Application.Interfaces;
using Bookstore.Application.Validators;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bookstore.Api.Controllers;

[ApiController]
[Route("api/v1/admin/orders")]
[Authorize(Roles = "Admin")]
public sealed class AdminOrdersController : ControllerBase
{
    private readonly IOrderService _orderService;

    public AdminOrdersController(IOrderService orderService)
    {
        _orderService = orderService;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<AdminOrderSummaryDto>>> GetOrders(
        [FromQuery] string? status,
        [FromQuery] int? page,
        [FromQuery] int? pageSize,
        CancellationToken cancellationToken)
    {
        var statusFilter = OrderValidators.ParseStatusFilter(status);
        return Ok(await _orderService.GetAdminOrdersAsync(statusFilter, page, pageSize, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AdminOrderDetailsDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        return Ok(await _orderService.GetAdminOrderByIdAsync(id, cancellationToken));
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<AdminOrderDetailsDto>> ChangeStatus(
        int id,
        [FromBody] ChangeOrderStatusRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Status is null)
        {
            throw new ValidationException("status", "Status is required.");
        }

        return Ok(await _orderService.ChangeOrderStatusAsync(
            GetUserId(),
            id,
            request.Status.Value,
            request.Note,
            cancellationToken));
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
