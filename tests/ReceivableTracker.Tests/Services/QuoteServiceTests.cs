using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Exceptions;
using ReceivableTracker.Api.Services;
using ReceivableTracker.Tests.Fakes;

namespace ReceivableTracker.Tests.Services;

public class QuoteServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 21);

    private readonly InMemoryStore _store = new();
    private readonly QuoteService _sut;
    private readonly InvoiceService _invoiceService;
    private readonly Customer _customer;

    public QuoteServiceTests()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero));
        var customerRepo = new FakeCustomerRepository(_store);

        _invoiceService = new InvoiceService(new FakeInvoiceRepository(_store), customerRepo, time);
        _sut = new QuoteService(new FakeQuoteRepository(_store), customerRepo, _invoiceService, time);

        _customer = _store.SeedCustomer("大安水電行", paymentTermsDays: 30);
    }

    /// <summary>18000 + 3500 × 2 = 25000，含稅 26250</summary>
    private SaveQuoteRequest ValidRequest(DateOnly? quoteDate = null) => new()
    {
        CustomerId = _customer.Id,
        QuoteDate = quoteDate ?? Today,
        ValidDays = 30,
        IncludeTax = true,
        Note = "浴室翻修",
        Items = new List<InvoiceItemRequest>
        {
            new() { Description = "浴室管線更新", Unit = "式", Quantity = 1, UnitPrice = 18000 },
            new() { Description = "面盆龍頭更換", Unit = "組", Quantity = 2, UnitPrice = 3500 }
        }
    };

    private async Task<QuoteDto> CreateAcceptedAsync()
    {
        var quote = await _sut.CreateDraftAsync(ValidRequest());
        await _sut.SendAsync(quote.Id);
        return await _sut.AcceptAsync(quote.Id);
    }

    // ───────── 建立與修改 ─────────

    [Fact]
    public async Task CreateDraftAsync_金額單號有效期限與單位都正確()
    {
        var result = await _sut.CreateDraftAsync(ValidRequest());

        Assert.Equal("QT-202612-0001", result.QuoteNo);
        Assert.Equal(QuoteStatus.Draft, result.Status);
        Assert.Equal(25000m, result.Subtotal);
        Assert.Equal(1250m, result.Tax);
        Assert.Equal(26250m, result.Total);
        Assert.Equal(new DateOnly(2027, 1, 20), result.ValidUntil);
        Assert.Equal("組", result.Items[1].Unit);
        Assert.Null(result.InvoiceId);
    }

    [Fact]
    public async Task CreateDraftAsync_報價單號和請款單號分開編()
    {
        await _invoiceService.CreateDraftAsync(new SaveInvoiceRequest
        {
            CustomerId = _customer.Id,
            IssueDate = Today,
            Items = new List<InvoiceItemRequest> { new() { Description = "測試", Quantity = 1, UnitPrice = 100 } }
        });
        await _sut.CreateDraftAsync(ValidRequest());

        var second = await _sut.CreateDraftAsync(ValidRequest());

        Assert.Equal("QT-202612-0002", second.QuoteNo);
    }

    [Fact]
    public async Task UpdateDraftAsync_替換品項並重算金額()
    {
        var quote = await _sut.CreateDraftAsync(ValidRequest());
        var request = ValidRequest();
        request.Items = new List<InvoiceItemRequest> { new() { Description = "熱水器安裝", Unit = "台", Quantity = 1, UnitPrice = 4500 } };

        var result = await _sut.UpdateDraftAsync(quote.Id, request);

        Assert.Single(result.Items);
        Assert.Equal(4725m, result.Total);
    }

    [Fact]
    public async Task UpdateDraftAsync_已送出的不能修改()
    {
        var quote = await _sut.CreateDraftAsync(ValidRequest());
        await _sut.SendAsync(quote.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.UpdateDraftAsync(quote.Id, ValidRequest()));
    }

    [Fact]
    public async Task DeleteDraftAsync_已送出的不能刪除()
    {
        var quote = await _sut.CreateDraftAsync(ValidRequest());
        await _sut.SendAsync(quote.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DeleteDraftAsync(quote.Id));
        Assert.Single(_store.Quotes);
    }

    // ───────── 狀態流程 ─────────

    [Fact]
    public async Task 狀態流程_草稿送出再接受()
    {
        var quote = await _sut.CreateDraftAsync(ValidRequest());

        var sent = await _sut.SendAsync(quote.Id);
        var accepted = await _sut.AcceptAsync(quote.Id);

        Assert.Equal(QuoteStatus.Sent, sent.Status);
        Assert.Equal(QuoteStatus.Accepted, accepted.Status);
    }

    [Fact]
    public async Task AcceptAsync_草稿不能直接接受()
    {
        var quote = await _sut.CreateDraftAsync(ValidRequest());

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.AcceptAsync(quote.Id));
    }

    [Fact]
    public async Task AcceptAsync_超過有效期限不能接受()
    {
        // 11/1 報價、有效 30 天 → 12/1 到期；今天 12/21 已過期
        var quote = await _sut.CreateDraftAsync(ValidRequest(new DateOnly(2026, 11, 1)));
        await _sut.SendAsync(quote.Id);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.AcceptAsync(quote.Id));

        Assert.Contains("有效期限", ex.Message);
    }

    [Fact]
    public async Task GetByIdAsync_已送出且超過有效期限時IsExpired為true()
    {
        var quote = await _sut.CreateDraftAsync(ValidRequest(new DateOnly(2026, 11, 1)));
        await _sut.SendAsync(quote.Id);

        var result = await _sut.GetByIdAsync(quote.Id);

        Assert.True(result.IsExpired);
    }

    [Fact]
    public async Task GetByIdAsync_有效期限當天不算過期()
    {
        var quote = await _sut.CreateDraftAsync(ValidRequest(Today.AddDays(-30)));   // 有效期限 = 今天
        await _sut.SendAsync(quote.Id);

        var result = await _sut.GetByIdAsync(quote.Id);

        Assert.Equal(Today, result.ValidUntil);
        Assert.False(result.IsExpired);
    }

    [Fact]
    public async Task RejectAsync_已送出可以拒絕()
    {
        var quote = await _sut.CreateDraftAsync(ValidRequest());
        await _sut.SendAsync(quote.Id);

        var result = await _sut.RejectAsync(quote.Id);

        Assert.Equal(QuoteStatus.Rejected, result.Status);
    }

    // ───────── 轉成請款單 ─────────

    [Fact]
    public async Task ConvertToInvoiceAsync_品項單位金額都帶到請款單()
    {
        var quote = await CreateAcceptedAsync();

        var invoice = await _sut.ConvertToInvoiceAsync(quote.Id);

        Assert.Equal(InvoiceStatus.Draft, invoice.Status);
        Assert.Equal(_customer.Id, invoice.CustomerId);
        Assert.Equal(Today, invoice.IssueDate);
        Assert.Equal(quote.Total, invoice.Total);
        Assert.Equal(new[] { "式", "組" }, invoice.Items.Select(i => i.Unit));
        Assert.Contains(quote.QuoteNo, invoice.Note);
        Assert.StartsWith("INV-", invoice.InvoiceNo);
    }

    [Fact]
    public async Task ConvertToInvoiceAsync_報價單會記住轉出的請款單()
    {
        var quote = await CreateAcceptedAsync();
        var invoice = await _sut.ConvertToInvoiceAsync(quote.Id);

        var result = await _sut.GetByIdAsync(quote.Id);

        Assert.Equal(invoice.Id, result.InvoiceId);
        Assert.Equal(invoice.InvoiceNo, result.InvoiceNo);
    }

    [Fact]
    public async Task ConvertToInvoiceAsync_不能重複轉換()
    {
        var quote = await CreateAcceptedAsync();
        await _sut.ConvertToInvoiceAsync(quote.Id);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.ConvertToInvoiceAsync(quote.Id));

        Assert.Contains("已經轉成請款單", ex.Message);
        Assert.Single(_store.Invoices);
    }

    [Fact]
    public async Task ConvertToInvoiceAsync_未接受的報價單不能轉()
    {
        var quote = await _sut.CreateDraftAsync(ValidRequest());
        await _sut.SendAsync(quote.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.ConvertToInvoiceAsync(quote.Id));
        Assert.Empty(_store.Invoices);
    }

    [Fact]
    public async Task ConvertToInvoiceAsync_不含稅的報價轉出來也不含稅()
    {
        var request = ValidRequest();
        request.IncludeTax = false;
        var quote = await _sut.CreateDraftAsync(request);
        await _sut.SendAsync(quote.Id);
        await _sut.AcceptAsync(quote.Id);

        var invoice = await _sut.ConvertToInvoiceAsync(quote.Id);

        Assert.Equal(0m, invoice.Tax);
        Assert.Equal(25000m, invoice.Total);
    }

    [Fact]
    public async Task GetByIdAsync_不存在時丟出NotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(999));
    }
}
