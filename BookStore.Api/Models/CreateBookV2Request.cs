using System.ComponentModel.DataAnnotations;

namespace BookStore.Api.Models;

public sealed class CreateBookV2Request
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Author { get; set; } = string.Empty;

    [Required]
    public Money Price { get; set; } = new();

    [MaxLength(20)]
    public string? Isbn { get; set; }
}
