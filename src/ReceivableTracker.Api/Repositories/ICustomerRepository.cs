using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.Repositories;

public interface ICustomerRepository
{
    Task<List<Customer>> GetAllAsync(string? keyword);
    Task<Customer?> GetByIdAsync(int id);
    Task<bool> ExistsAsync(int id);
    Task<bool> HasInvoicesAsync(int id);
    Task<bool> HasQuotesAsync(int id);
    Task AddAsync(Customer customer);
    void Remove(Customer customer);
    Task SaveChangesAsync();
}
