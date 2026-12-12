namespace HW5.Web.Models;

public sealed record OrderDetailsViewModel(
    Guid Id,
    string CustomerEmail,
    DateTimeOffset CreatedAt,
    string Status,
    decimal Total,
    IReadOnlyList<OrderDetailsItemViewModel> Items);

public sealed record OrderDetailsItemViewModel(
    string Name,
    decimal Price,
    int Quantity,
    decimal Total);
