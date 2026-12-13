using Microsoft.AspNetCore.Mvc;
using WebApplication3.Api.Contracts;
using WebApplication3.Application.Common.Abstractions;

namespace WebApplication3.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsApiController(IProductRepository products) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProductResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProductResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var catalog = await products.GetAllAsync(cancellationToken);
        return Ok(catalog.Select(product => new ProductResponse(
            product.Id,
            product.Name,
            product.Price,
            product.Stock)).ToList());
    }
}
