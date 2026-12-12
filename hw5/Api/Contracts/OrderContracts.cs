using System.ComponentModel.DataAnnotations;
using HW5.Domain;

namespace HW5.Api.Contracts;

public sealed record CreateOrderRequest
{
    [Required, EmailAddress, StringLength(254)]
    public string CustomerEmail { get; init; } = "";

    [Required, MinLength(1)]
    public List<CreateOrderItemRequest> Items { get; init; } = [];
}

public sealed record CreateOrderItemRequest
{
    public Guid ProductId { get; init; }

    [Range(1, 1000)]
    public int Quantity { get; init; }
}

public sealed record OrderItemResponse(Guid ProductId, string Name, decimal Price, int Quantity);

public sealed record OrderResponse(
    Guid Id,
    string CustomerEmail,
    DateTimeOffset CreatedAt,
    string Status,
    decimal Total,
    IReadOnlyList<OrderItemResponse> Items)
{
    public static OrderResponse FromDomain(Order order) =>
        new(
            order.Id,
            order.CustomerEmail,
            order.CreatedAt,
            order.Status.ToString(),
            order.Total,
            order.Items.Select(item =>
                new OrderItemResponse(item.ProductId, item.ProductName, item.UnitPrice, item.Quantity)).ToArray());
}
