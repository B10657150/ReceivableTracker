using ReceivableTracker.Api.DTOs;

namespace ReceivableTracker.Api.Services;

public interface IQuoteService
{
    Task<List<QuoteSummaryDto>> QueryAsync(QuoteQuery query);
    Task<QuoteDto> GetByIdAsync(int id);
    Task<QuoteDto> CreateDraftAsync(SaveQuoteRequest request);
    Task<QuoteDto> UpdateDraftAsync(int id, SaveQuoteRequest request);
    Task DeleteDraftAsync(int id);

    /// <summary>草稿 → 已送出</summary>
    Task<QuoteDto> SendAsync(int id);

    /// <summary>已送出 → 已接受（過期不可接受）</summary>
    Task<QuoteDto> AcceptAsync(int id);

    /// <summary>已送出 → 已拒絕</summary>
    Task<QuoteDto> RejectAsync(int id);

    /// <summary>已接受的報價單轉成請款單草稿，品項整批帶過去</summary>
    Task<InvoiceDto> ConvertToInvoiceAsync(int id);
}
