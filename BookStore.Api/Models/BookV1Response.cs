using System.Text.Json.Serialization;

namespace BookStore.Api.Models;

public sealed class BookV1Response
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? FullName { get; set; }

    public decimal Price { get; set; }

    public string? Isbn { get; set; }
}
