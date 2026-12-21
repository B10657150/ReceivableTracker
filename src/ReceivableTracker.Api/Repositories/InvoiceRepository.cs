using Microsoft.EntityFrameworkCore;
using ReceivableTracker.Api.Data;
using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.Repositories;

public class InvoiceRepository : IInvoiceRepository
{
    private readonly AppDbContext _db;

    public InvoiceRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Invoice>> QueryAsync(InvoiceQuery query)
    {
        var q = _db.Invoices
            .AsNoTracking()
            .Include(i => i.Customer)
            .AsQueryable();

        if (query.Status.HasValue)
            q = q.Where(i => i.Status == query.Status.Value);

        if (query.CustomerId.HasValue)
            q = q.Where(i => i.CustomerId == query.CustomerId.Value);

        if (query.From.HasValue)
            q = q.Where(i => i.IssueDate >= query.From.Value);

        if (query.To.HasValue)
            q = q.Where(i => i.IssueDate <= query.To.Value);

        return await q
            .OrderByDescending(i => i.IssueDate)
            .ThenByDescending(i => i.Id)
            .ToListAsync();
    }

    public Task<Invoice?> GetByIdWithDetailsAsync(int id) =>
        _db.Invoices
            .Include(i => i.Customer)
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == id);

    public Task<string?> GetLatestInvoiceNoAsync(string prefix) =>
        _db.Invoices
            .Where(i => i.InvoiceNo.StartsWith(prefix))
            .OrderByDescending(i => i.InvoiceNo)
            .Select(i => i.InvoiceNo)
            .FirstOrDefaultAsync();

    public async Task AddAsync(Invoice invoice) =>
        await _db.Invoices.AddAsync(invoice);

    public void Remove(Invoice invoice) =>
        _db.Invoices.Remove(invoice);

    public void RemoveItems(IEnumerable<InvoiceItem> items) =>
        _db.InvoiceItems.RemoveRange(items);

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}
