namespace ReceivableTracker.Api.Entities;

public class InvoiceItem
{
    public int Id { get; set; }

    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;

    public string Description { get; set; } = string.Empty;

    /// <summary>單位，例如：式、組、台、坪、工</summary>
    public string? Unit { get; set; }

    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    /// <summary>數量 × 單價，由 Service 計算後寫入</summary>
    public decimal Amount { get; set; }
}
