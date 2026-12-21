namespace ReceivableTracker.Api.Entities;

public class QuoteItem
{
    public int Id { get; set; }

    public int QuoteId { get; set; }
    public Quote Quote { get; set; } = null!;

    public string Description { get; set; } = string.Empty;
    public string? Unit { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }

    /// <summary>數量 × 單價，由 Service 計算後寫入</summary>
    public decimal Amount { get; set; }
}
