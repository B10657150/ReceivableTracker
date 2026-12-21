using ReceivableTracker.Api.DTOs;

namespace ReceivableTracker.Api.Services;

public interface IInvoiceService
{
    Task<List<InvoiceSummaryDto>> QueryAsync(InvoiceQuery query);
    Task<InvoiceDto> GetByIdAsync(int id);
    Task<InvoiceDto> CreateDraftAsync(SaveInvoiceRequest request);
    Task<InvoiceDto> UpdateDraftAsync(int id, SaveInvoiceRequest request);
    Task DeleteDraftAsync(int id);
    Task<InvoiceDto> IssueAsync(int id);
    Task<InvoiceDto> VoidAsync(int id);
}
