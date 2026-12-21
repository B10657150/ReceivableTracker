namespace ReceivableTracker.Api.Entities;

public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? ContactName { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }

    /// <summary>統一編號</summary>
    public string? TaxId { get; set; }

    /// <summary>付款天數，例如月結 30 天就是 30</summary>
    public int PaymentTermsDays { get; set; }

    public string? Address { get; set; }

    public DateTime CreatedAt { get; set; }

    public List<Invoice> Invoices { get; set; } = new();
    public List<Quote> Quotes { get; set; } = new();
}
