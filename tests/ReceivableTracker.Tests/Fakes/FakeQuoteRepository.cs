using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Repositories;

namespace ReceivableTracker.Tests.Fakes;

public class FakeQuoteRepository : IQuoteRepository
{
    private readonly InMemoryStore _store;

    public FakeQuoteRepository(InMemoryStore store)
    {
        _store = store;
    }

    public Task<List<Quote>> QueryAsync(QuoteQuery query)
    {
        var result = _store.Quotes
            .Where(q => !query.Status.HasValue || q.Status == query.Status.Value)
            .Where(q => !query.CustomerId.HasValue || q.CustomerId == query.CustomerId.Value)
            .OrderByDescending(q => q.QuoteDate)
            .ThenByDescending(q => q.Id)
            .ToList();
        return Task.FromResult(result);
    }

    public Task<Quote?> GetByIdWithDetailsAsync(int id) =>
        Task.FromResult(_store.Quotes.FirstOrDefault(q => q.Id == id));

    public Task<string?> GetLatestQuoteNoAsync(string prefix)
    {
        var latest = _store.Quotes
            .Where(q => q.QuoteNo.StartsWith(prefix))
            .OrderByDescending(q => q.QuoteNo)
            .Select(q => q.QuoteNo)
            .FirstOrDefault();
        return Task.FromResult(latest);
    }

    public Task AddAsync(Quote quote)
    {
        _store.Quotes.Add(quote);
        return Task.CompletedTask;
    }

    public void Remove(Quote quote) => _store.Quotes.Remove(quote);

    // 品項存在 Quote.Items 裡，Service 會自己 Clear()
    public void RemoveItems(IEnumerable<QuoteItem> items) { }

    public Task SaveChangesAsync()
    {
        _store.SaveChanges();
        return Task.CompletedTask;
    }
}
