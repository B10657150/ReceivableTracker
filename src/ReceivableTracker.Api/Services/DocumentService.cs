using Microsoft.Extensions.Options;
using QuestPDF.Fluent;
using ReceivableTracker.Api.Documents;

namespace ReceivableTracker.Api.Services;

public interface IDocumentService
{
    Task<(byte[] Pdf, string FileName)> GetQuotePdfAsync(int quoteId);
    Task<(byte[] Pdf, string FileName)> GetInvoicePdfAsync(int invoiceId);
}

/// <summary>
/// 產生 PDF：先用既有的 Service 取資料（找不到會丟 NotFoundException），
/// 再交給 DocumentModelFactory 組版面資料，最後由 BusinessDocument 排版。
/// </summary>
public class DocumentService : IDocumentService
{
    private readonly IQuoteService _quoteService;
    private readonly IInvoiceService _invoiceService;
    private readonly ICustomerService _customerService;
    private readonly DocumentSettings _settings;

    public DocumentService(
        IQuoteService quoteService,
        IInvoiceService invoiceService,
        ICustomerService customerService,
        IOptions<DocumentSettings> settings)
    {
        _quoteService = quoteService;
        _invoiceService = invoiceService;
        _customerService = customerService;
        _settings = settings.Value;
    }

    public async Task<(byte[] Pdf, string FileName)> GetQuotePdfAsync(int quoteId)
    {
        var quote = await _quoteService.GetByIdAsync(quoteId);
        var customer = await _customerService.GetByIdAsync(quote.CustomerId);

        var model = DocumentModelFactory.FromQuote(quote, customer, _settings);
        return (new BusinessDocument(model).GeneratePdf(), $"{quote.QuoteNo}.pdf");
    }

    public async Task<(byte[] Pdf, string FileName)> GetInvoicePdfAsync(int invoiceId)
    {
        var invoice = await _invoiceService.GetByIdAsync(invoiceId);
        var customer = await _customerService.GetByIdAsync(invoice.CustomerId);

        var model = DocumentModelFactory.FromInvoice(invoice, customer, _settings);
        return (new BusinessDocument(model).GeneratePdf(), $"{invoice.InvoiceNo}.pdf");
    }
}
