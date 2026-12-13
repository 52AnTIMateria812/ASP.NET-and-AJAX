using Microsoft.EntityFrameworkCore;
using WebApplication3.Domain;

namespace WebApplication3.Infrastructure;

public static class DbInitializer
{
    public static async Task SeedAsync(
        AppDbContext db,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Customers.AnyAsync(cancellationToken))
        {
            db.Customers.AddRange(
                new Customer("demo@example.com", "Демо-клиент"),
                new Customer("alice@example.com", "Алиса"));
        }

        if (!await db.Products.AnyAsync(cancellationToken))
        {
            db.Products.AddRange(
                new Product("Клавиатура", 4500m, 10),
                new Product("Мышь", 2500m, 20),
                new Product("Монитор", 25000m, 5));
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
