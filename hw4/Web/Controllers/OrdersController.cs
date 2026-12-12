using HW4.Application.Common.Abstractions;
using HW4.Application.Orders.CreateOrder;
using HW4.Application.Orders.GetOrder;
using HW4.Web.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HW4.Web.Controllers;

public sealed class OrdersController(
    IProductRepository products,
    CreateOrderUseCase createOrder,
    GetOrderUseCase getOrder) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Create(Guid? productId, CancellationToken cancellationToken)
    {
        var model = new CreateOrderViewModel { ProductId = productId };
        await PopulateProductsAsync(model, cancellationToken);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        CreateOrderViewModel model,
        CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var order = await createOrder.ExecuteAsync(
                    new CreateOrderCommand(
                        model.CustomerEmail,
                        [new CreateOrderLine(model.ProductId!.Value, model.Quantity)]),
                    cancellationToken);
                return RedirectToAction(nameof(Details), new { id = order.Id });
            }
            catch (KeyNotFoundException exception)
            {
                ModelState.AddModelError(nameof(model.ProductId), exception.Message);
            }
            catch (InvalidOperationException exception)
            {
                ModelState.AddModelError(string.Empty, exception.Message);
            }
        }

        await PopulateProductsAsync(model, cancellationToken);
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var order = await getOrder.ExecuteAsync(new GetOrderQuery(id), cancellationToken);
            var model = new OrderDetailsViewModel(
                order.Id,
                order.CustomerEmail,
                order.CreatedAt,
                order.Status.ToString(),
                order.Total,
                order.Items.Select(item => new OrderDetailsItemViewModel(
                    item.ProductName,
                    item.UnitPrice,
                    item.Quantity,
                    item.LineTotal)).ToArray());
            return View(model);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    private async Task PopulateProductsAsync(CreateOrderViewModel model, CancellationToken cancellationToken)
    {
        var availableProducts = await products.GetAllAsync(cancellationToken);
        model.Products = availableProducts
            .Where(product => product.Stock > 0)
            .Select(product => new SelectListItem(
                $"{product.Name} — {product.Price:N0} ₽ (остаток: {product.Stock})",
                product.Id.ToString(),
                product.Id == model.ProductId))
            .ToArray();
    }
}
