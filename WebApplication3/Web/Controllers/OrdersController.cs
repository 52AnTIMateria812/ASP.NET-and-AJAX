using Microsoft.AspNetCore.Mvc;
using WebApplication3.Application.Common.Abstractions;
using WebApplication3.Application.Orders.CancleOrder;
using WebApplication3.Application.Orders.CreateOrder;
using WebApplication3.Application.Orders.GetOrder;
using WebApplication3.Domain;
using WebApplication3.Web.Models;

namespace WebApplication3.Web.Controllers;

public sealed class OrdersController(
    CreateOrderUseCase createOrder,
    GetOrderUseCase getOrder,
    CancelOrderUseCase cancelOrder,
    IProductRepository products) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var model = new CreateOrderViewModel();
        await PopulateProductsAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateOrderViewModel model,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            await PopulateProductsAsync(model, cancellationToken);
            return View(model);
        }

        var command = new CreateOrderCommand(
            model.CustomerEmail,
            model.Items.Select(item =>
                new CreateOrderItem(item.ProductId, item.Quantity)).ToList());
        var result = await createOrder.ExecuteAsync(command, cancellationToken);

        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.Error!.Message);
            await PopulateProductsAsync(model, cancellationToken);
            return View(model);
        }

        return RedirectToAction(nameof(Details), new { id = result.Value });
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        var result = await getOrder.ExecuteAsync(new GetOrderQuery(id), cancellationToken);
        if (!result.IsSuccess)
            return NotFound(result.Error!.Message);

        var order = result.Value!;
        return View(new OrderDetailsViewModel
        {
            Id = order.Id,
            CustomerEmail = order.CustomerEmail,
            Status = order.Status.ToString(),
            Total = order.Total,
            CreatedAtUtc = order.CreatedAtUtc,
            CanBeCancelled = order.Status is not OrderStatus.Shipped
                and not OrderStatus.Cancelled,
            Items = order.Items.Select(item => new OrderItemViewModel
            {
                ProductId = item.ProductId,
                Name = item.Name,
                Price = item.Price,
                Quantity = item.Quantity
            }).ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken cancellationToken)
    {
        var result = await cancelOrder.ExecuteAsync(
            new CancelOrderCommand(id),
            cancellationToken);

        if (!result.IsSuccess)
            TempData["OrderError"] = result.Error!.Message;

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateProductsAsync(
        CreateOrderViewModel model,
        CancellationToken cancellationToken)
    {
        model.Products = (await products.GetAllAsync(cancellationToken))
            .Select(product => new ProductOptionViewModel(
                product.Id,
                product.Name,
                product.Price,
                product.Stock))
            .ToList();
    }
}
