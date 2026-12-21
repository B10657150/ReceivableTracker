using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.Services;

public static class QuoteMapper
{
    /// <summary>已送出、還沒回覆、而且今天已經超過有效期限，才算過期</summary>
    public static bool IsExpired(Quote q, DateOnly today) =>
        q.Status == QuoteStatus.Sent && today > q.ValidUntil;

    public static QuoteDto ToDto(Quote q, DateOnly today) => new(
        q.Id, q.QuoteNo, q.CustomerId, q.Customer.Name,
        q.QuoteDate, q.ValidUntil, q.Subtotal, q.Tax, q.Total,
        q.Status, IsExpired(q, today), q.Note,
        q.InvoiceId, q.Invoice?.InvoiceNo, q.CreatedAt,
        q.Items.Select(x => new InvoiceItemDto(x.Id, x.Description, x.Unit, x.Quantity, x.UnitPrice, x.Amount)).ToList());

    public static QuoteSummaryDto ToSummaryDto(Quote q, DateOnly today) => new(
        q.Id, q.QuoteNo, q.CustomerId, q.Customer.Name,
        q.QuoteDate, q.ValidUntil, q.Total, q.Status, IsExpired(q, today),
        q.InvoiceId, q.Invoice?.InvoiceNo);
}
