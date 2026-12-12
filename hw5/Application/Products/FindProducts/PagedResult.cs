namespace HW5.Application.Products.FindProducts;

public sealed record PagedResult<T>(IReadOnlyList<T> Data, Meta Meta)
{
    public PagedResult(IReadOnlyList<T> data, int page, int limit, int total)
        : this(data, Meta.Create(page, limit, total))
    {
    }
}

public sealed record Meta(
    int Page,
    int Limit,
    int Total,
    int TotalPages,
    bool HasNext,
    bool HasPrev)
{
    public static Meta Create(int page, int limit, int total) => new(
        page,
        limit,
        total,
        (int)Math.Ceiling(total / (double)limit),
        page * limit < total,
        page > 1);
}
