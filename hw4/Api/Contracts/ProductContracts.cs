using System.ComponentModel.DataAnnotations;

namespace HW4.Api.Contracts;

public sealed record ProductResponse(Guid Id, string Name, string Description, decimal Price, int Stock, int Version);

public sealed record CreateProductRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; init; } = "";

    [StringLength(500)]
    public string Description { get; init; } = "";

    [Range(0.01, 1000000)]
    public decimal Price { get; init; }

    [Range(0, 100000)]
    public int Stock { get; init; }
}

public sealed record ReplaceProductRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; init; } = "";

    [StringLength(500)]
    public string Description { get; init; } = "";

    [Range(0.01, 1000000)]
    public decimal Price { get; init; }

    [Range(0, 100000)]
    public int Stock { get; init; }
}

public sealed record PatchProductRequest
{
    [StringLength(100, MinimumLength = 2)]
    public string? Name { get; init; }

    [StringLength(500)]
    public string? Description { get; init; }

    [Range(0.01, 1000000)]
    public decimal? Price { get; init; }

    [Range(0, 100000)]
    public int? Stock { get; init; }
}
