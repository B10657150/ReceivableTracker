using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Exceptions;
using ReceivableTracker.Api.Services;
using ReceivableTracker.Tests.Fakes;

namespace ReceivableTracker.Tests.Services;

public class PaymentServiceTests
{
    // 測試裡的「今天」固定是 2026-12-21
    private static readonly DateOnly Today = new(2026, 12, 21);

    private readonly InMemoryStore _store = new();
    private readonly InvoiceService _invoiceService;
    private readonly PaymentService _sut;
    private readonly Customer _customer;

    public PaymentServiceTests()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero));
        var invoiceRepo = new FakeInvoiceRepository(_store);

        _invoiceService = new InvoiceService(invoiceRepo, new FakeCustomerRepository(_store), time);
        _sut = new PaymentService(invoiceRepo, new FakePaymentRepository(_store), time);

        _customer = _store.SeedCustomer("大安水電行", paymentTermsDays: 30);
    }

    /// <summary>建立並開立一張請款單，總額 10500（10000 + 5% 稅）</summary>
    private async Task<InvoiceDto> CreateIssuedInvoiceAsync(DateOnly? issueDate = null)
    {
        var draft = await _invoiceService.CreateDraftAsync(new SaveInvoiceRequest
        {
            CustomerId = _customer.Id,
            IssueDate = issueDate ?? new DateOnly(2026, 12, 1),
            IncludeTax = true,
            Items = new List<InvoiceItemRequest>
            {
                new() { Description = "廚房管線維修", Quantity = 1, UnitPrice = 10000 }
            }
        });
        return await _invoiceService.IssueAsync(draft.Id);
    }

    private static AddPaymentRequest Pay(decimal amount, DateOnly? paidDate = null) => new()
    {
        Amount = amount,
        PaidDate = paidDate ?? Today,
        Method = PaymentMethod.BankTransfer
    };

    // ───────── 新增收款 ─────────

    [Fact]
    public async Task AddPaymentAsync_一次收清後狀態為Paid()
    {
        var invoice = await CreateIssuedInvoiceAsync();

        var result = await _sut.AddPaymentAsync(invoice.Id, Pay(10500));

        Assert.Equal(PaymentStatus.Paid, result.PaymentStatus);
        Assert.Equal(10500m, result.PaidAmount);
        Assert.Equal(0m, result.Balance);
        Assert.Single(result.Payments);
    }

    [Fact]
    public async Task AddPaymentAsync_部分收款後狀態為PartiallyPaid()
    {
        var invoice = await CreateIssuedInvoiceAsync();

        var result = await _sut.AddPaymentAsync(invoice.Id, Pay(3000));

        Assert.Equal(PaymentStatus.PartiallyPaid, result.PaymentStatus);
        Assert.Equal(3000m, result.PaidAmount);
        Assert.Equal(7500m, result.Balance);
    }

    [Fact]
    public async Task AddPaymentAsync_分兩次收清後狀態為Paid()
    {
        var invoice = await CreateIssuedInvoiceAsync();
        await _sut.AddPaymentAsync(invoice.Id, Pay(6000, new DateOnly(2026, 12, 10)));

        var result = await _sut.AddPaymentAsync(invoice.Id, Pay(4500));

        Assert.Equal(PaymentStatus.Paid, result.PaymentStatus);
        Assert.Equal(2, result.Payments.Count);
        Assert.Equal(new DateOnly(2026, 12, 10), result.Payments[0].PaidDate);  // 依收款日排序
    }

    [Fact]
    public async Task AddPaymentAsync_沒填收款日時使用今天()
    {
        var invoice = await CreateIssuedInvoiceAsync();

        var result = await _sut.AddPaymentAsync(invoice.Id, new AddPaymentRequest { Amount = 1000 });

        Assert.Equal(Today, result.Payments[0].PaidDate);
    }

    [Fact]
    public async Task AddPaymentAsync_超過未收金額時丟出BusinessRuleException()
    {
        var invoice = await CreateIssuedInvoiceAsync();
        await _sut.AddPaymentAsync(invoice.Id, Pay(10000));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _sut.AddPaymentAsync(invoice.Id, Pay(501)));

        Assert.Contains("超過未收金額", ex.Message);
        Assert.Contains("500", ex.Message);
    }

    [Fact]
    public async Task AddPaymentAsync_已收清後不能再收款()
    {
        var invoice = await CreateIssuedInvoiceAsync();
        await _sut.AddPaymentAsync(invoice.Id, Pay(10500));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _sut.AddPaymentAsync(invoice.Id, Pay(1)));

        Assert.Contains("已經收清", ex.Message);
    }

    [Fact]
    public async Task AddPaymentAsync_草稿不能收款()
    {
        var draft = await _invoiceService.CreateDraftAsync(new SaveInvoiceRequest
        {
            CustomerId = _customer.Id,
            IssueDate = new DateOnly(2026, 12, 1),
            Items = new List<InvoiceItemRequest> { new() { Description = "測試", Quantity = 1, UnitPrice = 1000 } }
        });

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _sut.AddPaymentAsync(draft.Id, Pay(100)));

        Assert.Contains("草稿", ex.Message);
    }

    [Fact]
    public async Task AddPaymentAsync_作廢的請款單不能收款()
    {
        var invoice = await CreateIssuedInvoiceAsync();
        await _invoiceService.VoidAsync(invoice.Id);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(
            () => _sut.AddPaymentAsync(invoice.Id, Pay(100)));

        Assert.Contains("作廢", ex.Message);
    }

    [Fact]
    public async Task AddPaymentAsync_收款日不可晚於今天()
    {
        var invoice = await CreateIssuedInvoiceAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _sut.AddPaymentAsync(invoice.Id, Pay(100, Today.AddDays(1))));
    }

    [Fact]
    public async Task AddPaymentAsync_收款日不可早於開立日()
    {
        var invoice = await CreateIssuedInvoiceAsync(issueDate: new DateOnly(2026, 12, 1));

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _sut.AddPaymentAsync(invoice.Id, Pay(100, new DateOnly(2026, 11, 30))));
    }

    [Fact]
    public async Task AddPaymentAsync_請款單不存在時丟出NotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.AddPaymentAsync(999, Pay(100)));
    }

    // ───────── 查詢與刪除 ─────────

    [Fact]
    public async Task GetPaymentsAsync_依收款日排序()
    {
        var invoice = await CreateIssuedInvoiceAsync();
        await _sut.AddPaymentAsync(invoice.Id, Pay(1000, new DateOnly(2026, 12, 15)));
        await _sut.AddPaymentAsync(invoice.Id, Pay(2000, new DateOnly(2026, 12, 5)));

        var result = await _sut.GetPaymentsAsync(invoice.Id);

        Assert.Equal(new[] { 2000m, 1000m }, result.Select(p => p.Amount));
    }

    [Fact]
    public async Task DeletePaymentAsync_刪除後狀態回到未收款()
    {
        var invoice = await CreateIssuedInvoiceAsync();
        var paid = await _sut.AddPaymentAsync(invoice.Id, Pay(10500));

        await _sut.DeletePaymentAsync(paid.Payments[0].Id);

        var result = await _invoiceService.GetByIdAsync(invoice.Id);
        Assert.Equal(PaymentStatus.Unpaid, result.PaymentStatus);
        Assert.Equal(10500m, result.Balance);
        Assert.Empty(result.Payments);
    }

    [Fact]
    public async Task DeletePaymentAsync_收款紀錄不存在時丟出NotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.DeletePaymentAsync(999));
    }

    // ───────── 和請款單的連動 ─────────

    [Fact]
    public async Task VoidAsync_已有收款紀錄的請款單不能作廢()
    {
        var invoice = await CreateIssuedInvoiceAsync();
        await _sut.AddPaymentAsync(invoice.Id, Pay(1000));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() => _invoiceService.VoidAsync(invoice.Id));

        Assert.Contains("已有收款紀錄", ex.Message);
    }

    [Fact]
    public async Task VoidAsync_刪除收款紀錄後就可以作廢()
    {
        var invoice = await CreateIssuedInvoiceAsync();
        var paid = await _sut.AddPaymentAsync(invoice.Id, Pay(1000));
        await _sut.DeletePaymentAsync(paid.Payments[0].Id);

        var result = await _invoiceService.VoidAsync(invoice.Id);

        Assert.Equal(InvoiceStatus.Void, result.Status);
    }

    [Fact]
    public async Task GetByIdAsync_超過到期日未收清時顯示逾期天數()
    {
        // 11/1 開立、付款 30 天 → 12/1 到期；今天 12/21 → 逾期 20 天
        var invoice = await CreateIssuedInvoiceAsync(issueDate: new DateOnly(2026, 11, 1));

        var result = await _invoiceService.GetByIdAsync(invoice.Id);

        Assert.True(result.IsOverdue);
        Assert.Equal(20, result.OverdueDays);
    }

    [Fact]
    public async Task QueryAsync_可以只查逾期的請款單()
    {
        var overdue = await CreateIssuedInvoiceAsync(issueDate: new DateOnly(2026, 11, 1));
        await CreateIssuedInvoiceAsync(issueDate: new DateOnly(2026, 12, 15));   // 未到期

        var result = await _invoiceService.QueryAsync(new InvoiceQuery { Overdue = true });

        Assert.Single(result);
        Assert.Equal(overdue.Id, result[0].Id);
    }

    [Fact]
    public async Task QueryAsync_可以依收款狀態篩選()
    {
        var a = await CreateIssuedInvoiceAsync();
        await CreateIssuedInvoiceAsync();
        await _sut.AddPaymentAsync(a.Id, Pay(3000));

        var result = await _invoiceService.QueryAsync(new InvoiceQuery { PaymentStatus = PaymentStatus.PartiallyPaid });

        Assert.Single(result);
        Assert.Equal(a.Id, result[0].Id);
    }
}
