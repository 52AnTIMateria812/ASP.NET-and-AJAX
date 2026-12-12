using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;

namespace HW5.Api.Contracts;

public sealed record ProductQueryRequest
{
    [FromQuery(Name = "page")]
    [Range(1, 1000000)]
    public int Page { get; init; } = 1;

    [FromQuery(Name = "limit")]
    [Range(1, 100)]
    public int Limit { get; init; } = 20;

    [FromQuery(Name = "q")]
    [StringLength(200)]
    public string? Q { get; init; }

    [FromQuery(Name = "sort")]
    [StringLength(200)]
    public string? Sort { get; init; }
}
