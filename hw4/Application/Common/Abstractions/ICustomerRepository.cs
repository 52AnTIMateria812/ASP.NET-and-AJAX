using HW4.Domain;

namespace HW4.Application.Common.Abstractions;

public interface ICustomerRepository
{
    Task<Customer?> GetByEmailAsync(string email, CancellationToken cancellationToken);
    void Add(Customer customer);
}
