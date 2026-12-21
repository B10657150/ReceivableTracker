namespace ReceivableTracker.Api.Entities;

public class Invoice
{
    public int Id { get; set; }

    /// <summary>請款單號，例如 INV-202612-0001</summary>
    public string InvoiceNo { get; set; } = string.Empty;

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }

    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }

    public InvoiceStatus Status { get; set; }
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }

    public List<InvoiceItem> Items { get; set; } = new();
    public List<Payment> Payments { get; set; } = new();
}
