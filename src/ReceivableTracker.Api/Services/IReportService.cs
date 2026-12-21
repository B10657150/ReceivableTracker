using ReceivableTracker.Api.DTOs;

namespace ReceivableTracker.Api.Services;

public interface IReportService
{
    Task<ReceivableSummaryDto> GetSummaryAsync(int dueSoonDays);
    Task<List<InvoiceSummaryDto>> GetDueSoonAsync(int days);
    Task<AgingReportDto> GetAgingAsync(DateOnly? asOf);
    Task<CustomerStatementDto> GetStatementAsync(int customerId, int? year, int? month);
}
