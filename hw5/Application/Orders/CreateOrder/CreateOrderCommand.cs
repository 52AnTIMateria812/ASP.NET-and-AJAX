namespace HW5.Application.Orders.CreateOrder;

public sealed record CreateOrderCommand(
    string CustomerEmail,
    IReadOnlyCollection<CreateOrderLine> Items);

public sealed record CreateOrderLine(Guid ProductId, int Quantity);
