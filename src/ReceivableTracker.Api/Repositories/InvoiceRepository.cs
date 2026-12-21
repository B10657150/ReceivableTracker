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

    /// <summary>
    /// 只篩選資料庫裡有存的欄位（狀態、客戶、日期）。
    /// 收款狀態、逾期是算出來的，由 Service 在記憶體中篩選。
    /// </summary>
    public async Task<List<Invoice>> QueryAsync(InvoiceQuery query)
    {
        var q = _db.Invoices
            .AsNoTracking()
            .Include(i => i.Customer)
            .Include(i => i.Payments)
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
            .Include(i => i.Payments)
            .FirstOrDefaultAsync(i => i.Id == id);

    public Task<string?> GetLatestInvoiceNoAsync(string prefix) =>
        _db.Invoices
            .Where(i => i.InvoiceNo.StartsWith(prefix))
            .OrderByDescending(i => i.InvoiceNo)
            .Select(i => i.InvoiceNo)
            .FirstOrDefaultAsync();

    public Task<List<Invoice>> GetIssuedWithPaymentsAsync(int? customerId)
    {
        var q = _db.Invoices
            .AsNoTracking()
            .Include(i => i.Customer)
            .Include(i => i.Payments)
            .Where(i => i.Status == InvoiceStatus.Issued);

        if (customerId.HasValue)
            q = q.Where(i => i.CustomerId == customerId.Value);

        return q.ToListAsync();
    }

    public async Task AddAsync(Invoice invoice) =>
        await _db.Invoices.AddAsync(invoice);

    public void Remove(Invoice invoice) =>
        _db.Invoices.Remove(invoice);

    public void RemoveItems(IEnumerable<InvoiceItem> items) =>
        _db.InvoiceItems.RemoveRange(items);

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}
