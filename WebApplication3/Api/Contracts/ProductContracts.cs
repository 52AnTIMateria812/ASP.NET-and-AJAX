namespace WebApplication3.Api.Contracts;

public sealed record ProductResponse(
    Guid Id,
    string Name,
    decimal Price,
    int Stock);
