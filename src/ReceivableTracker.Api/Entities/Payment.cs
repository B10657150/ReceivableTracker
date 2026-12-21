namespace ReceivableTracker.Api.Entities;

/// <summary>收款紀錄：一張請款單可以分多次收款</summary>
public class Payment
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;

    public DateOnly PaidDate { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
}
