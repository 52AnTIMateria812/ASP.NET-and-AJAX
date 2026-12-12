using HW4.Application.Common.Abstractions;
using HW4.Domain;

namespace HW4.Application.Orders.CreateOrder;

public sealed class CreateOrderUseCase(
    ICustomerRepository customers,
    IProductRepository products,
    IOrderRepository orders,
    IUnitOfWork unitOfWork)
{
    public async Task<Order> ExecuteAsync(CreateOrderCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.CustomerEmail))
        {
            throw new ArgumentException("Укажите электронную почту покупателя.");
        }

        var requestedItems = command.Items
            .GroupBy(item => item.ProductId)
            .Select(group => new CreateOrderLine(group.Key, group.Sum(item => item.Quantity)))
            .ToArray();

        if (requestedItems.Length == 0 || requestedItems.Any(item => item.Quantity <= 0))
        {
            throw new ArgumentException("Добавьте в заказ товары с положительным количеством.");
        }

        var productIds = requestedItems.Select(item => item.ProductId).ToArray();
        var availableProducts = await products.GetByIdsAsync(productIds, cancellationToken);
        var productMap = availableProducts.ToDictionary(product => product.Id);

        if (productMap.Count != productIds.Length)
        {
            throw new KeyNotFoundException("Один или несколько товаров не найдены.");
        }

        foreach (var item in requestedItems)
        {
            productMap[item.ProductId].DecreaseStock(item.Quantity);
        }

        var email = command.CustomerEmail.Trim().ToLowerInvariant();
        var customer = await customers.GetByEmailAsync(email, cancellationToken);
        if (customer is null)
        {
            customer = new Customer(email);
            customers.Add(customer);
        }

        var orderItems = requestedItems
            .Select(item =>
            {
                var product = productMap[item.ProductId];
                return new OrderItem(product.Id, product.Name, product.Price, item.Quantity);
            })
            .ToArray();

        var order = new Order(customer.Id, email, orderItems);
        orders.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return order;
    }
}
