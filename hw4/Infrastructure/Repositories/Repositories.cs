using HW4.Application.Common.Abstractions;
using HW4.Domain;
using Microsoft.EntityFrameworkCore;

namespace HW4.Infrastructure.Repositories;

public sealed class ProductRepository(AppDbContext db) : IProductRepository
{
    public async Task<IReadOnlyList<Product>> GetAllAsync(CancellationToken cancellationToken) =>
        await db.Products.AsNoTracking().OrderBy(product => product.Name).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Product>> GetPageAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken) =>
        await db.Products.AsNoTracking()
            .OrderBy(product => product.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Products.SingleOrDefaultAsync(product => product.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Product>> GetByIdsAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken) =>
        await db.Products.Where(product => ids.Contains(product.Id)).ToListAsync(cancellationToken);

    public Task<bool> NameExistsAsync(string name, Guid? excludingId, CancellationToken cancellationToken) =>
        db.Products.AnyAsync(product =>
            product.Name.ToLower() == name.Trim().ToLower() &&
            (!excludingId.HasValue || product.Id != excludingId.Value),
            cancellationToken);

    public Task<bool> IsUsedInOrderAsync(Guid id, CancellationToken cancellationToken) =>
        db.OrderItems.AnyAsync(item => item.ProductId == id, cancellationToken);

    public void Add(Product product) => db.Products.Add(product);

    public void Remove(Product product) => db.Products.Remove(product);
}

public sealed class CustomerRepository(AppDbContext db) : ICustomerRepository
{
    public Task<Customer?> GetByEmailAsync(string email, CancellationToken cancellationToken) =>
        db.Customers.SingleOrDefaultAsync(
            customer => customer.Email == email.Trim().ToLower(),
            cancellationToken);

    public void Add(Customer customer) => db.Customers.Add(customer);
}

public sealed class OrderRepository(AppDbContext db) : IOrderRepository
{
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Orders.Include(order => order.Items)
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);

    public void Add(Order order) => db.Orders.Add(order);
}
