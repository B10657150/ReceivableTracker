using Microsoft.EntityFrameworkCore;
using ReceivableTracker.Api.Data;
using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.Repositories;

public class QuoteRepository : IQuoteRepository
{
    private readonly AppDbContext _db;

    public QuoteRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<Quote>> QueryAsync(QuoteQuery query)
    {
        var q = _db.Quotes
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Invoice)
            .AsQueryable();

        if (query.Status.HasValue)
            q = q.Where(x => x.Status == query.Status.Value);

        if (query.CustomerId.HasValue)
            q = q.Where(x => x.CustomerId == query.CustomerId.Value);

        return await q
            .OrderByDescending(x => x.QuoteDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync();
    }

    public Task<Quote?> GetByIdWithDetailsAsync(int id) =>
        _db.Quotes
            .Include(x => x.Customer)
            .Include(x => x.Items)
            .Include(x => x.Invoice)
            .FirstOrDefaultAsync(x => x.Id == id);

    public Task<string?> GetLatestQuoteNoAsync(string prefix) =>
        _db.Quotes
            .Where(x => x.QuoteNo.StartsWith(prefix))
            .OrderByDescending(x => x.QuoteNo)
            .Select(x => x.QuoteNo)
            .FirstOrDefaultAsync();

    public async Task AddAsync(Quote quote) =>
        await _db.Quotes.AddAsync(quote);

    public void Remove(Quote quote) =>
        _db.Quotes.Remove(quote);

    public void RemoveItems(IEnumerable<QuoteItem> items) =>
        _db.QuoteItems.RemoveRange(items);

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}
