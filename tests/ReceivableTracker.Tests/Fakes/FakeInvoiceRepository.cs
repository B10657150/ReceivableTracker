using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Repositories;

namespace ReceivableTracker.Tests.Fakes;

public class FakeInvoiceRepository : IInvoiceRepository
{
    private readonly InMemoryStore _store;

    public FakeInvoiceRepository(InMemoryStore store)
    {
        _store = store;
    }

    public Task<List<Invoice>> QueryAsync(InvoiceQuery query)
    {
        var result = _store.Invoices
            .Where(i => !query.Status.HasValue || i.Status == query.Status.Value)
            .Where(i => !query.CustomerId.HasValue || i.CustomerId == query.CustomerId.Value)
            .Where(i => !query.From.HasValue || i.IssueDate >= query.From.Value)
            .Where(i => !query.To.HasValue || i.IssueDate <= query.To.Value)
            .OrderByDescending(i => i.IssueDate)
            .ThenByDescending(i => i.Id)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<Invoice?> GetByIdWithDetailsAsync(int id) =>
        Task.FromResult(_store.Invoices.FirstOrDefault(i => i.Id == id));

    public Task<string?> GetLatestInvoiceNoAsync(string prefix)
    {
        var latest = _store.Invoices
            .Where(i => i.InvoiceNo.StartsWith(prefix))
            .OrderByDescending(i => i.InvoiceNo)
            .Select(i => i.InvoiceNo)
            .FirstOrDefault();
        return Task.FromResult(latest);
    }

    public Task<List<Invoice>> GetIssuedWithPaymentsAsync(int? customerId)
    {
        var result = _store.Invoices
            .Where(i => i.Status == InvoiceStatus.Issued)
            .Where(i => !customerId.HasValue || i.CustomerId == customerId.Value)
            .ToList();
        return Task.FromResult(result);
    }

    public Task AddAsync(Invoice invoice)
    {
        _store.Invoices.Add(invoice);
        return Task.CompletedTask;
    }

    public void Remove(Invoice invoice) =>
        _store.Invoices.Remove(invoice);

    // 品項存在 Invoice.Items 裡，Service 會自己 Clear()，這裡不用做事
    public void RemoveItems(IEnumerable<InvoiceItem> items) { }

    public Task SaveChangesAsync()
    {
        _store.SaveChanges();
        return Task.CompletedTask;
    }
}
