using Bookstore.Application.DTOs.Categories;
using Bookstore.Application.DTOs.Common;
using Bookstore.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Bookstore.Api.Controllers;

[ApiController]
[Route("api/v1/admin/categories")]
[Authorize(Roles = "Admin")]
public sealed class AdminCategoriesController : ControllerBase
{
    private readonly ICategoryService _categoryService;

    public AdminCategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminCategoryDto>>> GetCategories(
        CancellationToken cancellationToken)
    {
        return Ok(await _categoryService.GetAllAdminAsync(cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<AdminCategoryDto>> Create(
        [FromBody] CategoryRequest request,
        CancellationToken cancellationToken)
    {
        var category = await _categoryService.CreateAsync(request, cancellationToken);
        return Created($"/api/v1/admin/categories/{category.Id}", category);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<AdminCategoryDto>> Update(
        int id,
        [FromBody] CategoryRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _categoryService.UpdateAsync(id, request, cancellationToken));
    }

    [HttpPatch("{id:int}/activation")]
    public async Task<ActionResult<AdminCategoryDto>> UpdateActivation(
        int id,
        [FromBody] SetActivationRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(await _categoryService.SetActivationAsync(id, request.IsActive, cancellationToken));
    }
}
