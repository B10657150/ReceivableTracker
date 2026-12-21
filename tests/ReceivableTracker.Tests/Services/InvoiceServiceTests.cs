using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Exceptions;
using ReceivableTracker.Api.Services;
using ReceivableTracker.Tests.Fakes;

namespace ReceivableTracker.Tests.Services;

public class InvoiceServiceTests
{
    // 測試裡的「今天」固定是 2026-12-21
    private static readonly DateOnly Today = new(2026, 12, 21);

    private readonly InMemoryStore _store = new();
    private readonly InvoiceService _sut;
    private readonly Customer _customer;

    public InvoiceServiceTests()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero));

        _sut = new InvoiceService(
            new FakeInvoiceRepository(_store),
            new FakeCustomerRepository(_store),
            time);

        _customer = _store.SeedCustomer("大安水電行", paymentTermsDays: 30);
    }

    /// <summary>建立一份標準的請款單內容：18000 + 3500×2 = 25000</summary>
    private SaveInvoiceRequest ValidRequest(DateOnly? issueDate = null) => new()
    {
        CustomerId = _customer.Id,
        IssueDate = issueDate ?? Today,
        IncludeTax = true,
        Note = "浴室翻修",
        Items = new List<InvoiceItemRequest>
        {
            new() { Description = "浴室管線更新", Quantity = 1, UnitPrice = 18000 },
            new() { Description = "面盆龍頭（含安裝）", Quantity = 2, UnitPrice = 3500 }
        }
    };

    // ───────── 建立 ─────────

    [Fact]
    public async Task CreateDraftAsync_正確計算金額到期日與單號()
    {
        var result = await _sut.CreateDraftAsync(ValidRequest());

        Assert.Equal("INV-202612-0001", result.InvoiceNo);
        Assert.Equal(InvoiceStatus.Draft, result.Status);
        Assert.Equal(25000m, result.Subtotal);
        Assert.Equal(1250m, result.Tax);
        Assert.Equal(26250m, result.Total);
        Assert.Equal(new DateOnly(2027, 1, 20), result.DueDate);
        Assert.Equal("大安水電行", result.CustomerName);
        Assert.Equal(2, result.Items.Count);
        Assert.Equal(7000m, result.Items[1].Amount);
    }

    [Fact]
    public async Task CreateDraftAsync_沒填開立日時使用今天()
    {
        var request = ValidRequest();
        request.IssueDate = null;

        var result = await _sut.CreateDraftAsync(request);

        Assert.Equal(Today, result.IssueDate);
    }

    [Fact]
    public async Task CreateDraftAsync_同月份第二張單號遞增()
    {
        await _sut.CreateDraftAsync(ValidRequest());

        var second = await _sut.CreateDraftAsync(ValidRequest());

        Assert.Equal("INV-202612-0002", second.InvoiceNo);
    }

    [Fact]
    public async Task CreateDraftAsync_不同月份單號重新從0001開始()
    {
        await _sut.CreateDraftAsync(ValidRequest(new DateOnly(2026, 12, 21)));

        var january = await _sut.CreateDraftAsync(ValidRequest(new DateOnly(2027, 1, 5)));

        Assert.Equal("INV-202701-0001", january.InvoiceNo);
    }

    [Fact]
    public async Task CreateDraftAsync_不含稅時總額等於小計()
    {
        var request = ValidRequest();
        request.IncludeTax = false;

        var result = await _sut.CreateDraftAsync(request);

        Assert.Equal(0m, result.Tax);
        Assert.Equal(result.Subtotal, result.Total);
    }

    [Fact]
    public async Task CreateDraftAsync_客戶不存在時丟出BusinessRuleException()
    {
        var request = ValidRequest();
        request.CustomerId = 999;

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.CreateDraftAsync(request));
        Assert.Empty(_store.Invoices);
    }

    // ───────── 修改 ─────────

    [Fact]
    public async Task UpdateDraftAsync_替換品項並重新計算金額()
    {
        var created = await _sut.CreateDraftAsync(ValidRequest());

        var request = ValidRequest();
        request.Items = new List<InvoiceItemRequest>
        {
            new() { Description = "熱水器安裝", Quantity = 1, UnitPrice = 12000 }
        };

        var result = await _sut.UpdateDraftAsync(created.Id, request);

        Assert.Single(result.Items);
        Assert.Equal(12000m, result.Subtotal);
        Assert.Equal(600m, result.Tax);
        Assert.Equal(12600m, result.Total);
        Assert.Equal(created.InvoiceNo, result.InvoiceNo);  // 單號不變
    }

    [Fact]
    public async Task UpdateDraftAsync_換客戶時依新客戶付款天數重算到期日()
    {
        var created = await _sut.CreateDraftAsync(ValidRequest());
        var other = _store.SeedCustomer("信義裝潢工程", paymentTermsDays: 60);

        var request = ValidRequest();
        request.CustomerId = other.Id;

        var result = await _sut.UpdateDraftAsync(created.Id, request);

        Assert.Equal("信義裝潢工程", result.CustomerName);
        Assert.Equal(Today.AddDays(60), result.DueDate);
    }

    [Fact]
    public async Task UpdateDraftAsync_已開立的請款單不能修改()
    {
        var created = await _sut.CreateDraftAsync(ValidRequest());
        await _sut.IssueAsync(created.Id);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _sut.UpdateDraftAsync(created.Id, ValidRequest()));

        Assert.Contains("只有草稿可以修改", ex.Message);
    }

    [Fact]
    public async Task UpdateDraftAsync_請款單不存在時丟出NotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.UpdateDraftAsync(999, ValidRequest()));
    }

    // ───────── 刪除 ─────────

    [Fact]
    public async Task DeleteDraftAsync_草稿可以刪除()
    {
        var created = await _sut.CreateDraftAsync(ValidRequest());

        await _sut.DeleteDraftAsync(created.Id);

        Assert.Empty(_store.Invoices);
    }

    [Fact]
    public async Task DeleteDraftAsync_已開立的請款單不能刪除()
    {
        var created = await _sut.CreateDraftAsync(ValidRequest());
        await _sut.IssueAsync(created.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.DeleteDraftAsync(created.Id));
        Assert.Single(_store.Invoices);
    }

    // ───────── 開立 ─────────

    [Fact]
    public async Task IssueAsync_草稿開立後狀態變成Issued()
    {
        var created = await _sut.CreateDraftAsync(ValidRequest());

        var result = await _sut.IssueAsync(created.Id);

        Assert.Equal(InvoiceStatus.Issued, result.Status);
    }

    [Fact]
    public async Task IssueAsync_已開立的不能再開立一次()
    {
        var created = await _sut.CreateDraftAsync(ValidRequest());
        await _sut.IssueAsync(created.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.IssueAsync(created.Id));
    }

    [Fact]
    public async Task IssueAsync_沒有品項時不能開立()
    {
        // 正常流程 DTO 驗證會擋掉空品項，這裡直接塞資料測 Service 的防線
        var invoice = new Invoice
        {
            Customer = _customer,
            CustomerId = _customer.Id,
            InvoiceNo = "INV-202612-0001",
            Status = InvoiceStatus.Draft
        };
        _store.Invoices.Add(invoice);
        _store.SaveChanges();

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.IssueAsync(invoice.Id));

        Assert.Contains("沒有任何品項", ex.Message);
    }

    // ───────── 作廢 ─────────

    [Fact]
    public async Task VoidAsync_已開立的可以作廢()
    {
        var created = await _sut.CreateDraftAsync(ValidRequest());
        await _sut.IssueAsync(created.Id);

        var result = await _sut.VoidAsync(created.Id);

        Assert.Equal(InvoiceStatus.Void, result.Status);
    }

    [Fact]
    public async Task VoidAsync_草稿不能作廢()
    {
        var created = await _sut.CreateDraftAsync(ValidRequest());

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.VoidAsync(created.Id));
    }

    [Fact]
    public async Task VoidAsync_已作廢的不能再作廢()
    {
        var created = await _sut.CreateDraftAsync(ValidRequest());
        await _sut.IssueAsync(created.Id);
        await _sut.VoidAsync(created.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.VoidAsync(created.Id));
    }

    // ───────── 查詢 ─────────

    [Fact]
    public async Task QueryAsync_起日晚於迄日時丟出BusinessRuleException()
    {
        var query = new InvoiceQuery
        {
            From = new DateOnly(2026, 12, 31),
            To = new DateOnly(2026, 12, 1)
        };

        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.QueryAsync(query));
    }

    [Fact]
    public async Task QueryAsync_可依狀態篩選()
    {
        var a = await _sut.CreateDraftAsync(ValidRequest());
        await _sut.CreateDraftAsync(ValidRequest());
        await _sut.IssueAsync(a.Id);

        var result = await _sut.QueryAsync(new InvoiceQuery { Status = InvoiceStatus.Issued });

        Assert.Single(result);
        Assert.Equal(a.InvoiceNo, result[0].InvoiceNo);
    }

    [Fact]
    public async Task GetByIdAsync_請款單不存在時丟出NotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(999));
    }
}
