using HW5.Application.Common.Abstractions;
using HW5.Domain;

namespace HW5.Application.Orders.GetOrder;

public sealed class GetOrderUseCase(IOrderRepository orders)
{
    public async Task<Order> ExecuteAsync(GetOrderQuery query, CancellationToken cancellationToken)
    {
        return await orders.GetByIdAsync(query.Id, cancellationToken)
            ?? throw new KeyNotFoundException($"Заказ {query.Id} не найден.");
    }
}
