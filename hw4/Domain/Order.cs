namespace HW4.Domain;

public sealed class Order
{
    private Order()
    {
    }

    public Order(Guid customerId, string customerEmail, IReadOnlyCollection<OrderItem> items)
    {
        if (items.Count == 0)
        {
            throw new ArgumentException("В заказе должна быть хотя бы одна позиция.", nameof(items));
        }

        Id = Guid.NewGuid();
        CustomerId = customerId;
        CustomerEmail = customerEmail;
        CreatedAt = DateTimeOffset.UtcNow;
        Status = OrderStatus.Pending;
        Items = items.ToList();
    }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public string CustomerEmail { get; private set; } = "";
    public DateTimeOffset CreatedAt { get; private set; }
    public OrderStatus Status { get; private set; }
    public List<OrderItem> Items { get; private set; } = [];
    public decimal Total => Items.Sum(item => item.LineTotal);

    public void Cancel()
    {
        if (Status != OrderStatus.Pending)
        {
            throw new InvalidOperationException("Отменить можно только ожидающий заказ.");
        }

        Status = OrderStatus.Cancelled;
    }
}
