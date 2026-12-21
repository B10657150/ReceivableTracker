using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.Repositories;

public interface IInvoiceRepository
{
    Task<List<Invoice>> QueryAsync(InvoiceQuery query);

    /// <summary>取得請款單（含客戶與品項），會追蹤變更以便修改</summary>
    Task<Invoice?> GetByIdWithDetailsAsync(int id);

    /// <summary>取得某個前綴下目前最大的單號，例如 INV-202612-</summary>
    Task<string?> GetLatestInvoiceNoAsync(string prefix);

    /// <summary>報表用：取得已開立的請款單（含客戶與收款），唯讀</summary>
    Task<List<Invoice>> GetIssuedWithPaymentsAsync(int? customerId);

    Task AddAsync(Invoice invoice);
    void Remove(Invoice invoice);
    void RemoveItems(IEnumerable<InvoiceItem> items);
    Task SaveChangesAsync();
}
