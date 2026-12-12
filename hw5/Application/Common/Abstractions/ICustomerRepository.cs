using HW5.Domain;

namespace HW5.Application.Common.Abstractions;

public interface ICustomerRepository
{
    Task<Customer?> GetByEmailAsync(string email, CancellationToken cancellationToken);
    void Add(Customer customer);
}
