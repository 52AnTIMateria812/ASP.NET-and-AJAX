namespace HW4.Domain;

public sealed class Customer
{
    private Customer()
    {
    }

    public Customer(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ArgumentException("Электронная почта обязательна.", nameof(email));
        }

        Id = Guid.NewGuid();
        Email = email.Trim().ToLowerInvariant();
    }

    public Guid Id { get; private set; }
    public string Email { get; private set; } = "";
}
