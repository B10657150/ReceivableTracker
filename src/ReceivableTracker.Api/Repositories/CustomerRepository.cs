using Microsoft.EntityFrameworkCore;
using ReceivableTracker.Api.Data;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.Repositories;

public class CustomerRepository : ICustomerRepository
{
    private readonly AppDbContext _db;

    public CustomerRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Customer>> GetAllAsync(string? keyword)
    {
        var query = _db.Customers.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var k = keyword.Trim();
            query = query.Where(c =>
                c.Name.Contains(k) ||
                (c.ContactName != null && c.ContactName.Contains(k)) ||
                (c.TaxId != null && c.TaxId.Contains(k)));
        }

        return await query.OrderBy(c => c.Name).ToListAsync();
    }

    public Task<Customer?> GetByIdAsync(int id) =>
        _db.Customers.FirstOrDefaultAsync(c => c.Id == id);

    public Task<bool> ExistsAsync(int id) =>
        _db.Customers.AnyAsync(c => c.Id == id);

    public Task<bool> HasInvoicesAsync(int id) =>
        _db.Invoices.AnyAsync(i => i.CustomerId == id);

    public Task<bool> HasQuotesAsync(int id) =>
        _db.Quotes.AnyAsync(q => q.CustomerId == id);

    public async Task AddAsync(Customer customer) =>
        await _db.Customers.AddAsync(customer);

    public void Remove(Customer customer) =>
        _db.Customers.Remove(customer);

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}
