namespace ReceivableTracker.Api.Documents;

/// <summary>
/// PDF 上的公司資料與備註，設定在 appsettings.json 的 "Documents" 區段。
/// 換成真實客戶使用時，只要改設定檔，不用改程式。
/// </summary>
public class DocumentSettings
{
    public CompanyProfile Company { get; set; } = new();

    /// <summary>報價單下方的「合作備註」</summary>
    public List<string> QuoteNotes { get; set; } = new();

    /// <summary>請款單下方的「合作備註」，通常放匯款資訊</summary>
    public List<string> InvoiceNotes { get; set; } = new();

    /// <summary>品項表格至少顯示幾列（不足補空白列，版面比較像紙本）</summary>
    public int MinTableRows { get; set; } = 8;
}

public class CompanyProfile
{
    public string Name { get; set; } = string.Empty;
    public string? TaxId { get; set; }
    public string? ContactName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
}
