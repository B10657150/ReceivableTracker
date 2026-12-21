namespace ReceivableTracker.Api.Entities;

public class Quote
{
    public int Id { get; set; }

    /// <summary>報價單號，例如 QT-202612-0001</summary>
    public string QuoteNo { get; set; } = string.Empty;

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public DateOnly QuoteDate { get; set; }

    /// <summary>有效期限（含當天）</summary>
    public DateOnly ValidUntil { get; set; }

    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }

    public QuoteStatus Status { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>轉出的請款單；還沒轉就是 null</summary>
    public int? InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }

    public List<QuoteItem> Items { get; set; } = new();
}
