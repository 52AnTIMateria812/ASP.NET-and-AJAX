namespace HW4.Domain;

public sealed class Product
{
    private Product()
    {
    }

    public Product(string name, string description, decimal price, int stock)
    {
        SetDetails(name, description, price, stock);
        Id = Guid.NewGuid();
        Version = 1;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public decimal Price { get; private set; }
    public int Stock { get; private set; }
    public int Version { get; private set; }

    public void Update(string name, string description, decimal price, int stock)
    {
        SetDetails(name, description, price, stock);
        Version++;
    }

    public void DecreaseStock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Количество должно быть положительным.");
        }

        if (Stock < quantity)
        {
            throw new InvalidOperationException($"Недостаточно товара «{Name}» на складе.");
        }

        Stock -= quantity;
        Version++;
    }

    public void IncreaseStock(int quantity)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Количество должно быть положительным.");
        }

        Stock += quantity;
        Version++;
    }

    private void SetDetails(string name, string description, decimal price, int stock)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название товара обязательно.", nameof(name));
        }

        if (price <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(price), "Цена должна быть больше нуля.");
        }

        if (stock < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(stock), "Остаток не может быть отрицательным.");
        }

        Name = name.Trim();
        Description = description.Trim();
        Price = price;
        Stock = stock;
    }
}
