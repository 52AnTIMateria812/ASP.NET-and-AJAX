using HW5.Domain;
using HW5.Application.Products.FindProducts;

namespace HW5.Application.Common.Abstractions;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken);
    Task<PagedResult<Product>> FindManyAsync(ProductQuery query, CancellationToken cancellationToken);
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Product>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
    Task<bool> NameExistsAsync(string name, Guid? excludingId, CancellationToken cancellationToken);
    Task<bool> IsUsedInOrderAsync(Guid id, CancellationToken cancellationToken);
    void Add(Product product);
    void Remove(Product product);
}
