using HW4.Api.Contracts;
using HW4.Application.Orders.CancelOrder;
using HW4.Application.Orders.CreateOrder;
using HW4.Application.Orders.GetOrder;
using Microsoft.AspNetCore.Mvc;

namespace HW4.Api.Controllers;

[ApiController]
[Route("api/orders")]
public sealed class OrdersApiController(
    CreateOrderUseCase createOrder,
    GetOrderUseCase getOrder,
    CancelOrderUseCase cancelOrder) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateOrderRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateOrderCommand(
            request.CustomerEmail,
            request.Items.Select(item => new CreateOrderLine(item.ProductId, item.Quantity)).ToArray());
        var order = await createOrder.ExecuteAsync(command, cancellationToken);
        var response = OrderResponse.FromDomain(order);
        return CreatedAtAction(nameof(Get), new { id = order.Id }, response);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var order = await getOrder.ExecuteAsync(new GetOrderQuery(id), cancellationToken);
        return Ok(OrderResponse.FromDomain(order));
    }

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        await cancelOrder.ExecuteAsync(new CancelOrderCommand(id), cancellationToken);
        return NoContent();
    }
}
