using HW4.Api.Binding;
using HW4.Api.Contracts;
using HW4.Api.Infrastructure;
using HW4.Application.Common.Abstractions;
using HW4.Domain;
using Microsoft.AspNetCore.Mvc;

namespace HW4.Api.Controllers;

[ApiController]
[Route("api/products")]
public sealed class ProductsApiController(
    IProductRepository products,
    IUnitOfWork unitOfWork,
    IdempotencyStore idempotency) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProductResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProductResponse>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var result = await products.GetPageAsync(page, pageSize, cancellationToken);
        return Ok(result.Select(ToResponse).ToArray());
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

        var etag = GetEtag(product);
        Response.Headers.ETag = etag;
        var ifNoneMatch = Request.Headers.IfNoneMatch.ToString()
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (ifNoneMatch.Contains("*", StringComparer.Ordinal) || ifNoneMatch.Contains(etag, StringComparer.Ordinal))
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
        Response.Headers.ETag = GetEtag(product);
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
        Response.Headers.ETag = GetEtag(product);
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
        var ifMatch = Request.Headers.IfMatch.ToString().Trim();
        if (ifMatch.Length == 0)
        {
            return Problem(
                title: "Precondition Required",
                detail: "Передайте актуальный ETag в заголовке If-Match.",
                statusCode: StatusCodes.Status428PreconditionRequired);
        }

        var tags = ifMatch.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (!tags.Contains("*", StringComparer.Ordinal) && !tags.Contains(GetEtag(product), StringComparer.Ordinal))
        {
            return Problem(
                title: "Precondition Failed",
                detail: "Товар был изменён. Получите актуальную версию перед обновлением.",
                statusCode: StatusCodes.Status412PreconditionFailed);
        }

        return null;
    }

    private static string GetEtag(Product product) => $"\"{product.Version}\"";

    private static ProductResponse ToResponse(Product product) =>
        new(product.Id, product.Name, product.Description, product.Price, product.Stock, product.Version);
}
