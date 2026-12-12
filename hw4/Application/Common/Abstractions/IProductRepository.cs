using HW4.Domain;

namespace HW4.Application.Common.Abstractions;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<Product>> GetPageAsync(int page, int pageSize, CancellationToken cancellationToken);
    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Product>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
    Task<bool> NameExistsAsync(string name, Guid? excludingId, CancellationToken cancellationToken);
    Task<bool> IsUsedInOrderAsync(Guid id, CancellationToken cancellationToken);
    void Add(Product product);
    void Remove(Product product);
}
