using ReceivableTracker.Api.Documents;
using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Tests.Services;

/// <summary>PDF 的版面資料：確認報價單和請款單各自的標題、欄位、備註、合計列</summary>
public class DocumentModelFactoryTests
{
    private static readonly DocumentSettings Settings = new()
    {
        Company = new CompanyProfile { Name = "大安水電行", Phone = "02-2700-1234" },
        QuoteNotes = new() { "報價備註一", "報價備註二" },
        InvoiceNotes = new() { "匯款資訊" },
        MinTableRows = 12
    };

    private static readonly CustomerDto Customer = new(
        1, "宏達建設", "林經理", "02-2758-1234", "lin@example.com", "24536871", 60,
        DateTime.UtcNow, "台北市信義區松仁路 58 號");

    private static readonly List<InvoiceItemDto> Items = new()
    {
        new(1, "浴室管線更新", "式", 1, 18000, 18000),
        new(2, "面盆龍頭更換", "組", 2, 3500, 7000)
    };

    private static QuoteDto Quote(QuoteStatus status = QuoteStatus.Sent, string? note = "浴室翻修") => new(
        1, "QT-202612-0001", 1, "宏達建設",
        new DateOnly(2026, 12, 21), new DateOnly(2027, 1, 20),
        25000, 1250, 26250, status, false, note, null, null, DateTime.UtcNow, Items);

    private static InvoiceDto Invoice(InvoiceStatus status, decimal paid) => new(
        1, "INV-202612-0001", 1, "宏達建設",
        new DateOnly(2026, 12, 21), new DateOnly(2027, 2, 19),
        25000, 1250, 26250, status, null, DateTime.UtcNow, Items,
        paid, 26250 - paid,
        paid == 0 ? PaymentStatus.Unpaid : PaymentStatus.PartiallyPaid,
        false, 0, new List<PaymentDto>());

    [Fact]
    public void FromQuote_標題欄位與備註()
    {
        var m = DocumentModelFactory.FromQuote(Quote(), Customer, Settings);

        Assert.Equal("報價單", m.Title);
        Assert.Equal("報價單編號", m.NumberLabel);
        Assert.Equal("QT-202612-0001", m.Number);
        Assert.Contains(m.ExtraFields, f => f.Label == "有效期限" && f.Value == "2027/01/20");
        Assert.Contains(m.ExtraFields, f => f.Label == "案件名稱" && f.Value == "浴室翻修");
        Assert.Equal(new[] { "報價備註一", "報價備註二" }, m.Notes);
        Assert.Equal("專案負責人簽章", m.LeftSignatureLabel);
        Assert.Empty(m.ExtraTotals);
    }

    [Fact]
    public void FromQuote_草稿標題會註明()
    {
        var m = DocumentModelFactory.FromQuote(Quote(QuoteStatus.Draft), Customer, Settings);

        Assert.Equal("報價單（草稿）", m.Title);
    }

    [Fact]
    public void FromQuote_沒有備註時不顯示案件名稱()
    {
        var m = DocumentModelFactory.FromQuote(Quote(note: null), Customer, Settings);

        Assert.DoesNotContain(m.ExtraFields, f => f.Label == "案件名稱");
    }

    [Fact]
    public void FromQuote_公司與客戶資料正確帶入()
    {
        var m = DocumentModelFactory.FromQuote(Quote(), Customer, Settings);

        Assert.Equal("大安水電行", m.Company.Name);
        Assert.Equal("宏達建設", m.Customer.Name);
        Assert.Equal("台北市信義區松仁路 58 號", m.Customer.Address);
        Assert.Equal("24536871", m.Customer.TaxId);
    }

    [Fact]
    public void FromQuote_品項含單位與金額()
    {
        var m = DocumentModelFactory.FromQuote(Quote(), Customer, Settings);

        Assert.Equal(2, m.Lines.Count);
        Assert.Equal("組", m.Lines[1].Unit);
        Assert.Equal(7000m, m.Lines[1].Amount);
        Assert.Equal(26250m, m.Total);
        Assert.Equal(12, m.MinTableRows);
    }

    [Fact]
    public void FromInvoice_標題欄位與備註()
    {
        var m = DocumentModelFactory.FromInvoice(Invoice(InvoiceStatus.Issued, paid: 0), Customer, Settings);

        Assert.Equal("請款單", m.Title);
        Assert.Equal("請款單編號", m.NumberLabel);
        Assert.Contains(m.ExtraFields, f => f.Label == "付款期限" && f.Value == "2027/02/19");
        Assert.Equal(new[] { "匯款資訊" }, m.Notes);
        Assert.Equal("客戶簽收", m.RightSignatureLabel);
    }

    [Fact]
    public void FromInvoice_有部分收款時多印已收款與尚欠金額()
    {
        var m = DocumentModelFactory.FromInvoice(Invoice(InvoiceStatus.Issued, paid: 10000), Customer, Settings);

        Assert.Equal(2, m.ExtraTotals.Count);
        Assert.Equal(10000m, m.ExtraTotals[0].Amount);
        Assert.Equal(16250m, m.ExtraTotals[1].Amount);
        Assert.True(m.ExtraTotals[1].Highlight);
    }

    [Fact]
    public void FromInvoice_還沒收款時不印已收款列()
    {
        var m = DocumentModelFactory.FromInvoice(Invoice(InvoiceStatus.Issued, paid: 0), Customer, Settings);

        Assert.Empty(m.ExtraTotals);
    }

    [Theory]
    [InlineData(InvoiceStatus.Draft, "請款單（草稿）")]
    [InlineData(InvoiceStatus.Void, "請款單（作廢）")]
    public void FromInvoice_草稿與作廢標題會註明(InvoiceStatus status, string expected)
    {
        var m = DocumentModelFactory.FromInvoice(Invoice(status, paid: 0), Customer, Settings);

        Assert.Equal(expected, m.Title);
    }
}
