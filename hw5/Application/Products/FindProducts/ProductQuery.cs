namespace HW5.Application.Products.FindProducts;

public enum SortDirection
{
    Asc,
    Desc
}

public sealed record SortRule(string Field, SortDirection Direction);

public sealed class ProductQuery
{
    private static readonly IReadOnlyDictionary<string, string> AllowedSortFields =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["id"] = nameof(Domain.Product.Id),
            ["name"] = nameof(Domain.Product.Name),
            ["description"] = nameof(Domain.Product.Description),
            ["price"] = nameof(Domain.Product.Price),
            ["stock"] = nameof(Domain.Product.Stock),
            ["version"] = nameof(Domain.Product.Version)
        };

    public ProductQuery(int page, int limit, string? search, string? sort)
    {
        if (page < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(page), "Page must be greater than zero.");
        }

        if (limit is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(limit), "Limit must be between 1 and 100.");
        }

        Page = page;
        Limit = limit;
        Skip = checked((page - 1) * limit);
        Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        Sorts = ParseSort(sort);
    }

    public int Page { get; }
    public int Limit { get; }
    public int Skip { get; }
    public string? Search { get; }
    public IReadOnlyList<SortRule> Sorts { get; }

    private static IReadOnlyList<SortRule> ParseSort(string? sort)
    {
        if (string.IsNullOrWhiteSpace(sort))
        {
            return
            [
                new SortRule(nameof(Domain.Product.Name), SortDirection.Asc),
                new SortRule(nameof(Domain.Product.Id), SortDirection.Asc)
            ];
        }

        var result = new List<SortRule>();
        var fields = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var part in sort.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var bits = part.Split(':', 2, StringSplitOptions.TrimEntries);
            if (bits.Length != 2 || !AllowedSortFields.TryGetValue(bits[0], out var field))
            {
                throw new ArgumentException(
                    $"Invalid sort rule '{part}'. Use an allowed field followed by :asc or :desc.",
                    nameof(sort));
            }

            var direction = bits[1].ToLowerInvariant() switch
            {
                "asc" => SortDirection.Asc,
                "desc" => SortDirection.Desc,
                _ => throw new ArgumentException(
                    $"Invalid sort direction '{bits[1]}'. Use asc or desc.",
                    nameof(sort))
            };

            if (!fields.Add(field))
            {
                throw new ArgumentException($"Sort field '{bits[0]}' is duplicated.", nameof(sort));
            }

            result.Add(new SortRule(field, direction));
        }

        if (result.Count == 0)
        {
            throw new ArgumentException("At least one sort rule is required.", nameof(sort));
        }

        if (fields.Add(nameof(Domain.Product.Id)))
        {
            result.Add(new SortRule(nameof(Domain.Product.Id), SortDirection.Asc));
        }

        return result;
    }
}
