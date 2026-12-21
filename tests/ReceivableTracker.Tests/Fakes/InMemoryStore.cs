using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Tests.Fakes;

/// <summary>
/// 假的「資料庫」：用 List 存資料，讓兩個假 Repository 共用。
/// SaveChanges 時才配 Id，模擬 EF Core 的行為。
/// </summary>
public class InMemoryStore
{
    public List<Customer> Customers { get; } = new();
    public List<Invoice> Invoices { get; } = new();
    public List<Quote> Quotes { get; } = new();

    /// <summary>呼叫了幾次 SaveChanges，可以用來確認有沒有真的存檔</summary>
    public int SaveCount { get; private set; }

    private int _nextCustomerId = 1;
    private int _nextInvoiceId = 1;
    private int _nextItemId = 1;
    private int _nextPaymentId = 1;
    private int _nextQuoteId = 1;
    private int _nextQuoteItemId = 1;

    public void SaveChanges()
    {
        SaveCount++;

        foreach (var c in Customers.Where(c => c.Id == 0))
            c.Id = _nextCustomerId++;

        foreach (var invoice in Invoices)
        {
            if (invoice.Id == 0)
                invoice.Id = _nextInvoiceId++;

            foreach (var item in invoice.Items.Where(x => x.Id == 0))
            {
                item.Id = _nextItemId++;
                item.InvoiceId = invoice.Id;
            }

            foreach (var payment in invoice.Payments.Where(x => x.Id == 0))
            {
                payment.Id = _nextPaymentId++;
                payment.InvoiceId = invoice.Id;
            }
        }

        foreach (var quote in Quotes)
        {
            if (quote.Id == 0)
                quote.Id = _nextQuoteId++;

            foreach (var item in quote.Items.Where(x => x.Id == 0))
            {
                item.Id = _nextQuoteItemId++;
                item.QuoteId = quote.Id;
            }

            // 模擬 EF Core 的導覽屬性修正：設定 InvoiceId 後自動連上 Invoice
            if (quote.InvoiceId.HasValue && quote.Invoice is null)
                quote.Invoice = Invoices.FirstOrDefault(i => i.Id == quote.InvoiceId);
        }
    }

    /// <summary>測試用：直接塞一個客戶進去</summary>
    public Customer SeedCustomer(string name = "大安水電行", int paymentTermsDays = 30)
    {
        var customer = new Customer
        {
            Name = name,
            PaymentTermsDays = paymentTermsDays,
            CreatedAt = DateTime.UtcNow
        };
        Customers.Add(customer);
        SaveChanges();
        return customer;
    }
}
