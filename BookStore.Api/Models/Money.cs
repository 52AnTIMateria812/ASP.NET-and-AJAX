using System.ComponentModel.DataAnnotations;

namespace BookStore.Api.Models;

public sealed class Money
{
    [Range(0.01, 1_000_000)]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(3, MinimumLength = 3)]
    [RegularExpression("^[A-Z]{3}$", ErrorMessage = "Currency must be a 3-letter uppercase code.")]
    public string Currency { get; set; } = "RUB";
}
