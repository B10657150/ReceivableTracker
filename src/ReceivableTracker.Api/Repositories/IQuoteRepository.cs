using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.Repositories;

public interface IQuoteRepository
{
    Task<List<Quote>> QueryAsync(QuoteQuery query);

    /// <summary>取得報價單（含客戶、品項、轉出的請款單），會追蹤變更以便修改</summary>
    Task<Quote?> GetByIdWithDetailsAsync(int id);

    Task<string?> GetLatestQuoteNoAsync(string prefix);

    Task AddAsync(Quote quote);
    void Remove(Quote quote);
    void RemoveItems(IEnumerable<QuoteItem> items);
    Task SaveChangesAsync();
}
