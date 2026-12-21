using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.Documents;

/// <summary>
/// 把報價單、請款單轉成共用的 BusinessDocumentModel。
/// 純函式、不碰資料庫和 QuestPDF，方便寫單元測試。
/// </summary>
public static class DocumentModelFactory
{
    public static BusinessDocumentModel FromQuote(QuoteDto quote, CustomerDto customer, DocumentSettings settings)
    {
        var title = quote.Status switch
        {
            QuoteStatus.Draft => "報價單（草稿）",
            _ => "報價單"
        };

        var extra = new List<LabeledValue> { new("有效期限", quote.ValidUntil.ToString("yyyy/MM/dd")) };
        if (!string.IsNullOrWhiteSpace(quote.Note))
            extra.Add(new LabeledValue("案件名稱", quote.Note));

        return new BusinessDocumentModel(
            Title: title,
            NumberLabel: "報價單編號",
            Number: quote.QuoteNo,
            DateLabel: "報價日期",
            Date: quote.QuoteDate,
            ExtraFields: extra,
            Company: Company(settings),
            Customer: Customer(customer),
            Lines: Lines(quote.Items),
            Subtotal: quote.Subtotal,
            Tax: quote.Tax,
            Total: quote.Total,
            ExtraTotals: new List<LabeledAmount>(),
            Notes: settings.QuoteNotes.ToList(),
            LeftSignatureLabel: "專案負責人簽章",
            RightSignatureLabel: "客戶簽章",
            MinTableRows: settings.MinTableRows);
    }

    public static BusinessDocumentModel FromInvoice(InvoiceDto invoice, CustomerDto customer, DocumentSettings settings)
    {
        var title = invoice.Status switch
        {
            InvoiceStatus.Draft => "請款單（草稿）",
            InvoiceStatus.Void => "請款單（作廢）",
            _ => "請款單"
        };

        var extra = new List<LabeledValue> { new("付款期限", invoice.DueDate.ToString("yyyy/MM/dd")) };
        if (!string.IsNullOrWhiteSpace(invoice.Note))
            extra.Add(new LabeledValue("案件名稱", invoice.Note));

        // 已開立的請款單多印「已收款／尚欠金額」，客戶一看就知道還要付多少
        var extraTotals = new List<LabeledAmount>();
        if (invoice.Status == InvoiceStatus.Issued && invoice.PaidAmount > 0)
        {
            extraTotals.Add(new LabeledAmount("已收款 Paid", invoice.PaidAmount));
            extraTotals.Add(new LabeledAmount("尚欠金額 Balance", invoice.Balance, Highlight: true));
        }

        return new BusinessDocumentModel(
            Title: title,
            NumberLabel: "請款單編號",
            Number: invoice.InvoiceNo,
            DateLabel: "請款日期",
            Date: invoice.IssueDate,
            ExtraFields: extra,
            Company: Company(settings),
            Customer: Customer(customer),
            Lines: Lines(invoice.Items),
            Subtotal: invoice.Subtotal,
            Tax: invoice.Tax,
            Total: invoice.Total,
            ExtraTotals: extraTotals,
            Notes: settings.InvoiceNotes.ToList(),
            LeftSignatureLabel: "開立人簽章",
            RightSignatureLabel: "客戶簽收",
            MinTableRows: settings.MinTableRows);
    }

    private static PartyInfo Company(DocumentSettings s) =>
        new(s.Company.Name, s.Company.TaxId, s.Company.ContactName, s.Company.Email, s.Company.Phone, s.Company.Address);

    private static PartyInfo Customer(CustomerDto c) =>
        new(c.Name, c.TaxId, c.ContactName, c.Email, c.Phone, c.Address);

    private static List<DocumentLine> Lines(IEnumerable<InvoiceItemDto> items) =>
        items.Select(i => new DocumentLine(i.Description, i.Quantity, i.Unit, i.UnitPrice, i.Amount)).ToList();
}
