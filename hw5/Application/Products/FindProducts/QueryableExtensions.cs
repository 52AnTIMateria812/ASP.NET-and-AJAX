using System.Linq.Expressions;

namespace HW5.Application.Products.FindProducts;

public static class QueryableExtensions
{
    public static IQueryable<T> ApplySort<T>(
        this IQueryable<T> source,
        IEnumerable<SortRule> sorts)
    {
        IOrderedQueryable<T>? ordered = null;

        foreach (var rule in sorts)
        {
            var parameter = Expression.Parameter(typeof(T), "x");
            var property = Expression.PropertyOrField(parameter, rule.Field);
            Expression key = property.Type == typeof(decimal)
                ? Expression.Convert(property, typeof(double))
                : property;
            var selector = Expression.Lambda(key, parameter);
            var method = (ordered is null, rule.Direction) switch
            {
                (true, SortDirection.Asc) => nameof(Queryable.OrderBy),
                (true, SortDirection.Desc) => nameof(Queryable.OrderByDescending),
                (false, SortDirection.Asc) => nameof(Queryable.ThenBy),
                _ => nameof(Queryable.ThenByDescending)
            };

            var call = Expression.Call(
                typeof(Queryable),
                method,
                [typeof(T), key.Type],
                ordered?.Expression ?? source.Expression,
                Expression.Quote(selector));
            ordered = (IOrderedQueryable<T>)source.Provider.CreateQuery<T>(call);
        }

        return ordered ?? source;
    }
}
