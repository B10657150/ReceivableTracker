using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.Services;

/// <summary>
/// Entity → DTO 的轉換。
/// 收款狀態和逾期要用到「今天」，所以 today 由呼叫端傳進來，
/// 這裡不自己抓時間，測試時才能控制。
/// </summary>
public static class InvoiceMapper
{
    public static InvoiceDto ToDto(Invoice i, DateOnly today)
    {
        var s = Summarize(i, today);

        return new InvoiceDto(
            i.Id, i.InvoiceNo, i.CustomerId, i.Customer.Name,
            i.IssueDate, i.DueDate, i.Subtotal, i.Tax, i.Total,
            i.Status, i.Note, i.CreatedAt,
            i.Items.Select(x => new InvoiceItemDto(x.Id, x.Description, x.Unit, x.Quantity, x.UnitPrice, x.Amount)).ToList(),
            s.PaidAmount, s.Balance, s.Status, s.IsOverdue, s.OverdueDays,
            i.Payments
                .OrderBy(p => p.PaidDate)
                .ThenBy(p => p.Id)
                .Select(ToPaymentDto)
                .ToList());
    }

    public static InvoiceSummaryDto ToSummaryDto(Invoice i, DateOnly today)
    {
        var s = Summarize(i, today);

        return new InvoiceSummaryDto(
            i.Id, i.InvoiceNo, i.CustomerId, i.Customer.Name,
            i.IssueDate, i.DueDate, i.Total, i.Status,
            s.PaidAmount, s.Balance, s.Status, s.IsOverdue, s.OverdueDays);
    }

    public static PaymentDto ToPaymentDto(Payment p) =>
        new(p.Id, p.InvoiceId, p.PaidDate, p.Amount, p.Method, p.Note, p.CreatedAt);

    private static PaymentSummary Summarize(Invoice i, DateOnly today) =>
        InvoicePaymentCalculator.Summarize(
            i.Status, i.Total, i.DueDate, i.Payments.Select(p => p.Amount), today);
}
