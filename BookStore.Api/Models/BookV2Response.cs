namespace BookStore.Api.Models;

public sealed class BookV2Response
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Author { get; set; } = string.Empty;

    public Money Price { get; set; } = new();

    public string? Isbn { get; set; }
}
