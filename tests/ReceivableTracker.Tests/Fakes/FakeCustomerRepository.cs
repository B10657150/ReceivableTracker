using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Repositories;

namespace ReceivableTracker.Tests.Fakes;

public class FakeCustomerRepository : ICustomerRepository
{
    private readonly InMemoryStore _store;

    public FakeCustomerRepository(InMemoryStore store)
    {
        _store = store;
    }

    public Task<List<Customer>> GetAllAsync(string? keyword)
    {
        var result = _store.Customers
            .Where(c => string.IsNullOrWhiteSpace(keyword) || c.Name.Contains(keyword.Trim()))
            .OrderBy(c => c.Name)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<Customer?> GetByIdAsync(int id) =>
        Task.FromResult(_store.Customers.FirstOrDefault(c => c.Id == id));

    public Task<bool> ExistsAsync(int id) =>
        Task.FromResult(_store.Customers.Any(c => c.Id == id));

    public Task<bool> HasInvoicesAsync(int id) =>
        Task.FromResult(_store.Invoices.Any(i => i.CustomerId == id));

    public Task<bool> HasQuotesAsync(int id) =>
        Task.FromResult(_store.Quotes.Any(q => q.CustomerId == id));

    public Task AddAsync(Customer customer)
    {
        _store.Customers.Add(customer);
        return Task.CompletedTask;
    }

    public void Remove(Customer customer) =>
        _store.Customers.Remove(customer);

    public Task SaveChangesAsync()
    {
        _store.SaveChanges();
        return Task.CompletedTask;
    }
}
