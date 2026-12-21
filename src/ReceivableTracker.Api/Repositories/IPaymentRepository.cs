using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.Repositories;

/// <summary>
/// 新增收款是透過 Invoice.Payments.Add()，所以這裡只需要「查單筆」和「刪除」。
/// </summary>
public interface IPaymentRepository
{
    /// <summary>取得收款紀錄（含所屬請款單）</summary>
    Task<Payment?> GetByIdWithInvoiceAsync(int id);

    void Remove(Payment payment);
    Task SaveChangesAsync();
}
