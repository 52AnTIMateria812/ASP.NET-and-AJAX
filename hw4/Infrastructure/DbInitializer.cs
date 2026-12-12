using HW4.Domain;
using Microsoft.EntityFrameworkCore;

namespace HW4.Infrastructure;

public static class DbInitializer
{
    public static async Task InitializeAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);

        if (await db.Products.AnyAsync(cancellationToken))
        {
            return;
        }

        db.Products.AddRange(
            new Product("Беспроводные наушники", "Компактные наушники с чистым звучанием и удобным кейсом.", 5990m, 12),
            new Product("Настольная лампа", "Лаконичная лампа с тёплым регулируемым светом.", 3290m, 8),
            new Product("Рюкзак городской", "Прочный рюкзак для ноутбука и повседневных поездок.", 7490m, 5),
            new Product("Термокружка", "Стальная кружка, которая сохраняет напиток горячим.", 1890m, 20));

        await db.SaveChangesAsync(cancellationToken);
    }
}
