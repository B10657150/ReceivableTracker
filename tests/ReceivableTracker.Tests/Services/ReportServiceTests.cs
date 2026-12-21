using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Exceptions;
using ReceivableTracker.Api.Services;
using ReceivableTracker.Tests.Fakes;

namespace ReceivableTracker.Tests.Services;

/// <summary>
/// 計算細節已經在 ReceivableReportCalculatorTests 測過，
/// 這裡測 Service 的參數驗證，以及和請款、收款串起來的完整流程。
/// </summary>
public class ReportServiceTests
{
    private static readonly DateOnly Today = new(2026, 12, 21);

    private readonly InMemoryStore _store = new();
    private readonly InvoiceService _invoiceService;
    private readonly PaymentService _paymentService;
    private readonly ReportService _sut;
    private readonly Customer _customer;

    public ReportServiceTests()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 21, 10, 0, 0, TimeSpan.Zero));
        var invoiceRepo = new FakeInvoiceRepository(_store);
        var customerRepo = new FakeCustomerRepository(_store);

        _invoiceService = new InvoiceService(invoiceRepo, customerRepo, time);
        _paymentService = new PaymentService(invoiceRepo, new FakePaymentRepository(_store), time);
        _sut = new ReportService(invoiceRepo, customerRepo, time);

        _customer = _store.SeedCustomer("大安水電行", paymentTermsDays: 30);
    }

    /// <summary>建立並開立請款單，總額 = amount × 1.05</summary>
    private async Task<InvoiceDto> IssueAsync(DateOnly issueDate, decimal amount)
    {
        var draft = await _invoiceService.CreateDraftAsync(new SaveInvoiceRequest
        {
            CustomerId = _customer.Id,
            IssueDate = issueDate,
            IncludeTax = true,
            Items = new List<InvoiceItemRequest> { new() { Description = "工程款", Quantity = 1, UnitPrice = amount } }
        });
        return await _invoiceService.IssueAsync(draft.Id);
    }

    // ───────── 應收總覽 ─────────

    [Fact]
    public async Task GetSummaryAsync_和請款收款串起來的完整流程()
    {
        var overdue = await IssueAsync(new DateOnly(2026, 11, 1), 10000);   // 12/1 到期，總額 10500
        await IssueAsync(new DateOnly(2026, 12, 20), 20000);                // 1/19 到期，總額 21000
        await _paymentService.AddPaymentAsync(overdue.Id, new AddPaymentRequest { Amount = 500, PaidDate = Today });

        var result = await _sut.GetSummaryAsync(dueSoonDays: 7);

        Assert.Equal(31000m, result.TotalReceivable);   // 10000 + 21000
        Assert.Equal(10000m, result.OverdueAmount);
        Assert.Equal(1, result.OverdueInvoiceCount);
        Assert.Equal(500m, result.CollectedThisMonth);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(91)]
    public async Task GetSummaryAsync_天數超出範圍時丟出BusinessRuleException(int days)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.GetSummaryAsync(days));
    }

    // ───────── 即將到期 ─────────

    [Fact]
    public async Task GetDueSoonAsync_回傳即將到期的請款單並帶收款資訊()
    {
        var soon = await IssueAsync(new DateOnly(2026, 11, 25), 1000);   // 12/25 到期
        await IssueAsync(new DateOnly(2026, 12, 20), 1000);              // 1/19 到期，不在 7 天內

        var result = await _sut.GetDueSoonAsync(days: 7);

        Assert.Single(result);
        Assert.Equal(soon.Id, result[0].Id);
        Assert.Equal(PaymentStatus.Unpaid, result[0].PaymentStatus);
    }

    // ───────── 帳齡 ─────────

    [Fact]
    public async Task GetAgingAsync_沒填基準日時用今天()
    {
        await IssueAsync(new DateOnly(2026, 11, 1), 10000);

        var result = await _sut.GetAgingAsync(asOf: null);

        Assert.Equal(Today, result.AsOf);
        Assert.Equal(10500m, result.Totals.Days1To30);   // 逾期 20 天
    }

    [Fact]
    public async Task GetAgingAsync_基準日晚於今天時丟出BusinessRuleException()
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.GetAgingAsync(Today.AddDays(1)));
    }

    // ───────── 對帳表 ─────────

    [Fact]
    public async Task GetStatementAsync_沒填年月時用本月()
    {
        var invoice = await IssueAsync(new DateOnly(2026, 12, 1), 10000);
        await _paymentService.AddPaymentAsync(invoice.Id, new AddPaymentRequest { Amount = 4000, PaidDate = Today });

        var result = await _sut.GetStatementAsync(_customer.Id, year: null, month: null);

        Assert.Equal(2026, result.Year);
        Assert.Equal(12, result.Month);
        Assert.Equal(0m, result.OpeningBalance);
        Assert.Equal(10500m, result.InvoicedAmount);
        Assert.Equal(4000m, result.ReceivedAmount);
        Assert.Equal(6500m, result.ClosingBalance);
    }

    [Fact]
    public async Task GetStatementAsync_客戶不存在時丟出NotFoundException()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetStatementAsync(999, 2026, 12));
    }

    [Theory]
    [InlineData(2026, 0)]
    [InlineData(2026, 13)]
    [InlineData(1999, 12)]
    public async Task GetStatementAsync_年月不合法時丟出BusinessRuleException(int year, int month)
    {
        await Assert.ThrowsAsync<BusinessRuleException>(() => _sut.GetStatementAsync(_customer.Id, year, month));
    }
}
