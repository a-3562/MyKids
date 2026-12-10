using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyKids.Api.Common.Pagination;
using MyKids.Api.Domain.Enums;

namespace MyKids.Api.Features.Products;

[ApiController]
[Route("products")]
[Tags("Products")]
public sealed class ProductsController(ProductService productService) : ControllerBase
{
    /// <summary>Lists active products with search, filters, sorting and pagination.</summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType<PagedResult<ProductResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<PagedResult<ProductResponse>> List([FromQuery] ProductQuery query, CancellationToken cancellationToken) =>
        await productService.ListAsync(query, cancellationToken);

    /// <summary>Returns one active product.</summary>
    [HttpGet("{id:guid}")]
    [AllowAnonymous]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ProductResponse> Get(Guid id, CancellationToken cancellationToken) =>
        await productService.GetAsync(id, cancellationToken);

    /// <summary>Creates a product (Admin). A positive initialStock is recorded in the inventory history.</summary>
    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Admin))]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var product = await productService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = product.Id }, product);
    }

    /// <summary>
    /// Updates only the fields you send (Admin). Omitted fields keep their value; send description "" to clear it.
    /// Stock is changed with POST /products/{id}/stock.
    /// </summary>
    [HttpPatch("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ProductResponse> Update(Guid id, UpdateProductRequest request, CancellationToken cancellationToken) =>
        await productService.UpdateAsync(id, request, cancellationToken);

    /// <summary>Deletes a product (Admin). It is hidden, not removed, because past orders reference it.</summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await productService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Adds (positive) or removes (negative) stock (Admin). Stock can never go below zero.</summary>
    [HttpPost("{id:guid}/stock")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    [ProducesResponseType<ProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ProductResponse> AdjustStock(Guid id, AdjustStockRequest request, CancellationToken cancellationToken) =>
        await productService.AdjustStockAsync(id, request, cancellationToken);

    /// <summary>Lists every stock change for a product, newest first (Admin).</summary>
    [HttpGet("{id:guid}/inventory-history")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    [ProducesResponseType<PagedResult<InventoryAdjustmentResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<PagedResult<InventoryAdjustmentResponse>> History(
        Guid id,
        [FromQuery] PaginationQuery query,
        CancellationToken cancellationToken) =>
        await productService.GetHistoryAsync(id, query, cancellationToken);
}
