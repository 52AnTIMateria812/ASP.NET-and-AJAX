using HW5.Api.Binding;
using HW5.Api.Contracts;
using HW5.Api.Infrastructure;
using HW5.Application.Common.Abstractions;
using HW5.Application.Products.FindProducts;
using HW5.Domain;
using Microsoft.AspNetCore.Mvc;

namespace HW5.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsApiController(
    IProductRepository products,
    IUnitOfWork unitOfWork,
    IdempotencyStore idempotency) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ProductResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProductResponse>>> GetAll(
        [FromQuery] ProductQueryRequest request,
        CancellationToken cancellationToken = default)
    {
        var query = new ProductQuery(request.Page, request.Limit, request.Q, request.Sort);
        var result = await products.FindManyAsync(query, cancellationToken);
        return Ok(new PagedResult<ProductResponse>(
            result.Data.Select(ToResponse).ToArray(),
            result.Meta));
    }

    [HttpGet("by-ids")]
    public async Task<ActionResult<IReadOnlyList<ProductResponse>>> GetByIds(
        [FromQuery, ModelBinder(BinderType = typeof(CsvGuidArrayBinder))] Guid[] ids,
        CancellationToken cancellationToken)
    {
        if (ids.Length == 0)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "At least one product id is required.",
                Status = StatusCodes.Status400BadRequest,
                Instance = HttpContext.Request.Path
            });
        }

        var result = await products.GetByIdsAsync(ids, cancellationToken);
        return Ok(result.Select(ToResponse).ToArray());
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status304NotModified)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var product = await products.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return Problem(title: "Product not found", statusCode: StatusCodes.Status404NotFound);
        }

        var etag = GetEtag(product.Id, product.Version);
        Response.Headers.ETag = etag;
        var ifNoneMatch = Request.GetTypedHeaders().IfNoneMatch;
        if (ifNoneMatch?.Any(tag => tag.Tag == "*" || tag.Tag == etag) == true)
        {
            return StatusCode(StatusCodes.Status304NotModified);
        }

        return Ok(ToResponse(product));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ProductResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateProductRequest request,
        CancellationToken cancellationToken)
    {
        var key = Request.Headers["Idempotency-Key"].ToString().Trim();
        if (key.Length is 0 or > 200)
        {
            return Problem(
                title: "Idempotency-Key is required.",
                detail: "Send an Idempotency-Key header with 1 to 200 characters.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var cached = await idempotency.GetOrCreateAsync(key, async () =>
        {
            var name = request.Name.Trim();
            if (await products.NameExistsAsync(name, null, cancellationToken))
            {
                throw new InvalidOperationException("Товар с таким названием уже существует.");
            }

            var product = new Product(name, request.Description, request.Price, request.Stock);
            products.Add(product);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            var location = Url.Action(nameof(Get), new { id = product.Id })
                ?? $"/api/products/{product.Id}";
            return new IdempotencyStore.CachedResponse(
                StatusCodes.Status201Created,
                location,
                ToResponse(product),
                DateTimeOffset.UtcNow.AddHours(24));
        });

        Response.Headers.Location = cached.Location;
        Response.Headers.ETag = GetEtag(cached.Body.Id, cached.Body.Version);
        return StatusCode(cached.StatusCode, cached.Body);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Replace(
        Guid id,
        [FromBody] ReplaceProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = await GetForUpdate(id, cancellationToken);
        if (product is null)
        {
            return Problem(title: "Product not found", statusCode: StatusCodes.Status404NotFound);
        }

        var precondition = CheckIfMatch(product);
        if (precondition is not null)
        {
            return precondition;
        }

        if (await products.NameExistsAsync(request.Name, id, cancellationToken))
        {
            return Problem(title: "Conflict", detail: "Товар с таким названием уже существует.", statusCode: StatusCodes.Status409Conflict);
        }

        product.Update(request.Name, request.Description, request.Price, request.Stock);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        Response.Headers.ETag = GetEtag(product.Id, product.Version);
        return Ok(ToResponse(product));
    }

    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Patch(
        Guid id,
        [FromBody] PatchProductRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Name is null && request.Description is null && request.Price is null && request.Stock is null)
        {
            return Problem(
                title: "Patch body is empty.",
                detail: "Provide at least one product field to update.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        var product = await GetForUpdate(id, cancellationToken);
        if (product is null)
        {
            return Problem(title: "Product not found", statusCode: StatusCodes.Status404NotFound);
        }

        var precondition = CheckIfMatch(product);
        if (precondition is not null)
        {
            return precondition;
        }

        var name = request.Name?.Trim() ?? product.Name;
        if (await products.NameExistsAsync(name, id, cancellationToken))
        {
            return Problem(title: "Conflict", detail: "Товар с таким названием уже существует.", statusCode: StatusCodes.Status409Conflict);
        }

        product.Update(
            name,
            request.Description ?? product.Description,
            request.Price ?? product.Price,
            request.Stock ?? product.Stock);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        Response.Headers.ETag = GetEtag(product.Id, product.Version);
        return Ok(ToResponse(product));
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var product = await GetForUpdate(id, cancellationToken);
        if (product is null)
        {
            return Problem(title: "Product not found", statusCode: StatusCodes.Status404NotFound);
        }

        var precondition = CheckIfMatch(product);
        if (precondition is not null)
        {
            return precondition;
        }

        if (await products.IsUsedInOrderAsync(id, cancellationToken))
        {
            return Problem(
                title: "Conflict",
                detail: "Нельзя удалить товар, который уже входит в заказ.",
                statusCode: StatusCodes.Status409Conflict);
        }

        products.Remove(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private Task<Product?> GetForUpdate(Guid id, CancellationToken cancellationToken) =>
        products.GetByIdAsync(id, cancellationToken);

    private IActionResult? CheckIfMatch(Product product)
    {
        var ifMatch = Request.GetTypedHeaders().IfMatch;
        if (ifMatch is null || ifMatch.Count == 0)
        {
            return Problem(
                title: "Precondition Required",
                detail: "Передайте актуальный ETag в заголовке If-Match.",
                statusCode: StatusCodes.Status428PreconditionRequired);
        }

        var etag = GetEtag(product.Id, product.Version);
        if (!ifMatch.Any(tag => tag.Tag == "*" || (!tag.IsWeak && tag.Tag == etag)))
        {
            return Problem(
                title: "Precondition Failed",
                detail: "Товар был изменён. Получите актуальную версию перед обновлением.",
                statusCode: StatusCodes.Status412PreconditionFailed);
        }

        return null;
    }

    private static string GetEtag(Guid id, int version) => $"\"product-{id:D}-v{version}\"";

    private static ProductResponse ToResponse(Product product) =>
        new(product.Id, product.Name, product.Description, product.Price, product.Stock, product.Version);
}
