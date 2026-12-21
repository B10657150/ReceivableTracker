using Microsoft.EntityFrameworkCore;
using Npgsql;
using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Exceptions;
using ReceivableTracker.Api.Repositories;

namespace ReceivableTracker.Api.Services;

public class QuoteService : IQuoteService
{
    private readonly IQuoteRepository _quoteRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly IInvoiceService _invoiceService;
    private readonly TimeProvider _timeProvider;

    public QuoteService(
        IQuoteRepository quoteRepo,
        ICustomerRepository customerRepo,
        IInvoiceService invoiceService,
        TimeProvider timeProvider)
    {
        _quoteRepo = quoteRepo;
        _customerRepo = customerRepo;
        _invoiceService = invoiceService;
        _timeProvider = timeProvider;
    }

    public async Task<List<QuoteSummaryDto>> QueryAsync(QuoteQuery query)
    {
        var today = Today();
        var quotes = await _quoteRepo.QueryAsync(query);
        return quotes.Select(q => QuoteMapper.ToSummaryDto(q, today)).ToList();
    }

    public async Task<QuoteDto> GetByIdAsync(int id) =>
        ToDto(await GetEntityOrThrowAsync(id));

    public async Task<QuoteDto> CreateDraftAsync(SaveQuoteRequest request)
    {
        var customer = await _customerRepo.GetByIdAsync(request.CustomerId)
            ?? throw new BusinessRuleException($"客戶不存在（Id = {request.CustomerId}）。");

        var quoteDate = request.QuoteDate ?? Today();
        var prefix = InvoiceCalculator.QuoteNoPrefix(quoteDate);

        var quote = new Quote
        {
            Customer = customer,
            CustomerId = customer.Id,
            QuoteNo = InvoiceCalculator.NextInvoiceNo(prefix, await _quoteRepo.GetLatestQuoteNoAsync(prefix)),
            Status = QuoteStatus.Draft,
            CreatedAt = DateTime.UtcNow
        };

        ApplyContent(quote, request, quoteDate);

        await _quoteRepo.AddAsync(quote);
        await SaveNewQuoteAsync();

        return ToDto(quote);
    }

    public async Task<QuoteDto> UpdateDraftAsync(int id, SaveQuoteRequest request)
    {
        var quote = await GetEntityOrThrowAsync(id);
        EnsureStatus(quote, QuoteStatus.Draft, "只有草稿可以修改。");

        if (quote.CustomerId != request.CustomerId)
        {
            quote.Customer = await _customerRepo.GetByIdAsync(request.CustomerId)
                ?? throw new BusinessRuleException($"客戶不存在（Id = {request.CustomerId}）。");
            quote.CustomerId = request.CustomerId;
        }

        _quoteRepo.RemoveItems(quote.Items.ToList());
        quote.Items.Clear();

        ApplyContent(quote, request, request.QuoteDate ?? quote.QuoteDate);

        await _quoteRepo.SaveChangesAsync();
        return ToDto(quote);
    }

    public async Task DeleteDraftAsync(int id)
    {
        var quote = await GetEntityOrThrowAsync(id);
        EnsureStatus(quote, QuoteStatus.Draft, "只有草稿可以刪除。");

        _quoteRepo.Remove(quote);
        await _quoteRepo.SaveChangesAsync();
    }

    public async Task<QuoteDto> SendAsync(int id)
    {
        var quote = await GetEntityOrThrowAsync(id);
        EnsureStatus(quote, QuoteStatus.Draft, "只有草稿可以送出。");

        if (quote.Items.Count == 0)
            throw new BusinessRuleException("報價單沒有任何品項，無法送出。");

        quote.Status = QuoteStatus.Sent;
        await _quoteRepo.SaveChangesAsync();
        return ToDto(quote);
    }

    public async Task<QuoteDto> AcceptAsync(int id)
    {
        var quote = await GetEntityOrThrowAsync(id);
        EnsureStatus(quote, QuoteStatus.Sent, "只有已送出的報價單可以標記為接受。");

        if (QuoteMapper.IsExpired(quote, Today()))
            throw new BusinessRuleException($"報價單已超過有效期限（{quote.ValidUntil:yyyy/MM/dd}），請重新報價。");

        quote.Status = QuoteStatus.Accepted;
        await _quoteRepo.SaveChangesAsync();
        return ToDto(quote);
    }

    public async Task<QuoteDto> RejectAsync(int id)
    {
        var quote = await GetEntityOrThrowAsync(id);
        EnsureStatus(quote, QuoteStatus.Sent, "只有已送出的報價單可以標記為拒絕。");

        quote.Status = QuoteStatus.Rejected;
        await _quoteRepo.SaveChangesAsync();
        return ToDto(quote);
    }

    public async Task<InvoiceDto> ConvertToInvoiceAsync(int id)
    {
        var quote = await GetEntityOrThrowAsync(id);
        EnsureStatus(quote, QuoteStatus.Accepted, "只有客戶已接受的報價單可以轉成請款單。");

        if (quote.InvoiceId.HasValue)
            throw new BusinessRuleException($"這張報價單已經轉成請款單（{quote.Invoice?.InvoiceNo ?? $"Id = {quote.InvoiceId}"}）。");

        // 透過 InvoiceService 建立，單號、金額、到期日都照請款單原本的規則
        var invoice = await _invoiceService.CreateDraftAsync(new SaveInvoiceRequest
        {
            CustomerId = quote.CustomerId,
            IssueDate = Today(),
            IncludeTax = quote.Tax > 0,
            Note = string.IsNullOrWhiteSpace(quote.Note)
                ? $"依報價單 {quote.QuoteNo}"
                : $"{quote.Note}（依報價單 {quote.QuoteNo}）",
            Items = quote.Items
                .OrderBy(i => i.Id)
                .Select(i => new InvoiceItemRequest
                {
                    Description = i.Description,
                    Unit = i.Unit,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice
                })
                .ToList()
        });

        quote.InvoiceId = invoice.Id;
        await _quoteRepo.SaveChangesAsync();

        return invoice;
    }

    // ───────── 私有方法 ─────────

    private async Task<Quote> GetEntityOrThrowAsync(int id) =>
        await _quoteRepo.GetByIdWithDetailsAsync(id)
        ?? throw new NotFoundException($"找不到報價單（Id = {id}）。");

    private static void EnsureStatus(Quote quote, QuoteStatus expected, string message)
    {
        if (quote.Status != expected)
            throw new BusinessRuleException(message);
    }

    /// <summary>金額計算和請款單共用 InvoiceCalculator，兩邊算出來一定一樣</summary>
    private static void ApplyContent(Quote quote, SaveQuoteRequest r, DateOnly quoteDate)
    {
        quote.QuoteDate = quoteDate;
        quote.ValidUntil = quoteDate.AddDays(r.ValidDays);
        quote.Note = string.IsNullOrWhiteSpace(r.Note) ? null : r.Note.Trim();

        foreach (var item in r.Items)
        {
            quote.Items.Add(new QuoteItem
            {
                Description = item.Description.Trim(),
                Unit = string.IsNullOrWhiteSpace(item.Unit) ? null : item.Unit.Trim(),
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                Amount = InvoiceCalculator.CalculateItemAmount(item.Quantity, item.UnitPrice)
            });
        }

        quote.Subtotal = quote.Items.Sum(i => i.Amount);
        quote.Tax = InvoiceCalculator.CalculateTax(quote.Subtotal, r.IncludeTax);
        quote.Total = quote.Subtotal + quote.Tax;
    }

    private async Task SaveNewQuoteAsync()
    {
        try
        {
            await _quoteRepo.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new BusinessRuleException("報價單號重複，請再送出一次。");
        }
    }

    private DateOnly Today() => _timeProvider.Today();

    private QuoteDto ToDto(Quote q) => QuoteMapper.ToDto(q, Today());
}
