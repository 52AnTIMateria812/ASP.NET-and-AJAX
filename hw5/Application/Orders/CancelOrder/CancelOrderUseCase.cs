using HW5.Application.Common.Abstractions;
using HW5.Domain;

namespace HW5.Application.Orders.CancelOrder;

public sealed class CancelOrderUseCase(
    IOrderRepository orders,
    IProductRepository products,
    IUnitOfWork unitOfWork)
{
    public async Task ExecuteAsync(CancelOrderCommand command, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(command.OrderId, cancellationToken)
            ?? throw new KeyNotFoundException($"Заказ {command.OrderId} не найден.");

        order.Cancel();

        var productIds = order.Items.Select(item => item.ProductId).ToArray();
        var availableProducts = await products.GetByIdsAsync(productIds, cancellationToken);
        var productMap = availableProducts.ToDictionary(product => product.Id);
        foreach (var item in order.Items)
        {
            if (productMap.TryGetValue(item.ProductId, out var product))
            {
                product.IncreaseStock(item.Quantity);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
