using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Exceptions;
using ReceivableTracker.Api.Repositories;

namespace ReceivableTracker.Api.Services;

/// <summary>
/// 報表 Service：負責驗證參數、從 Repository 取資料，
/// 實際的計算交給 ReceivableReportCalculator。
/// </summary>
public class ReportService : IReportService
{
    private const int MaxDueSoonDays = 90;

    private readonly IInvoiceRepository _invoiceRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly TimeProvider _timeProvider;

    public ReportService(
        IInvoiceRepository invoiceRepo,
        ICustomerRepository customerRepo,
        TimeProvider timeProvider)
    {
        _invoiceRepo = invoiceRepo;
        _customerRepo = customerRepo;
        _timeProvider = timeProvider;
    }

    public async Task<ReceivableSummaryDto> GetSummaryAsync(int dueSoonDays)
    {
        ValidateDays(dueSoonDays);

        var invoices = await _invoiceRepo.GetIssuedWithPaymentsAsync(customerId: null);
        return ReceivableReportCalculator.Summarize(invoices, _timeProvider.Today(), dueSoonDays);
    }

    public async Task<List<InvoiceSummaryDto>> GetDueSoonAsync(int days)
    {
        ValidateDays(days);

        var today = _timeProvider.Today();
        var invoices = await _invoiceRepo.GetIssuedWithPaymentsAsync(customerId: null);

        return ReceivableReportCalculator
            .DueSoon(invoices, today, days)
            .Select(i => InvoiceMapper.ToSummaryDto(i, today))
            .ToList();
    }

    public async Task<AgingReportDto> GetAgingAsync(DateOnly? asOf)
    {
        var today = _timeProvider.Today();
        var date = asOf ?? today;

        if (date > today)
            throw new BusinessRuleException("帳齡基準日不可晚於今天。");

        var invoices = await _invoiceRepo.GetIssuedWithPaymentsAsync(customerId: null);
        return ReceivableReportCalculator.Aging(invoices, date);
    }

    public async Task<CustomerStatementDto> GetStatementAsync(int customerId, int? year, int? month)
    {
        var customer = await _customerRepo.GetByIdAsync(customerId)
            ?? throw new NotFoundException($"找不到客戶（Id = {customerId}）。");

        var today = _timeProvider.Today();
        var y = year ?? today.Year;
        var m = month ?? today.Month;

        if (m is < 1 or > 12)
            throw new BusinessRuleException("月份必須在 1～12 之間。");

        if (y is < 2000 or > 2100)
            throw new BusinessRuleException("年份必須在 2000～2100 之間。");

        var invoices = await _invoiceRepo.GetIssuedWithPaymentsAsync(customerId);
        return ReceivableReportCalculator.Statement(customer, invoices, y, m);
    }

    private static void ValidateDays(int days)
    {
        if (days is < 0 or > MaxDueSoonDays)
            throw new BusinessRuleException($"天數必須在 0～{MaxDueSoonDays} 之間。");
    }
}
