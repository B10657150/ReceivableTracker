namespace ReceivableTracker.Api.Documents;

/// <summary>公司或客戶的聯絡資料</summary>
public record PartyInfo(
    string Name,
    string? TaxId,
    string? ContactName,
    string? Email,
    string? Phone,
    string? Address);

public record DocumentLine(
    string Description,
    decimal Quantity,
    string? Unit,
    decimal UnitPrice,
    decimal Amount);

public record LabeledValue(string Label, string Value);

public record LabeledAmount(string Label, decimal Amount, bool Highlight = false);

/// <summary>
/// 報價單和請款單共用的「版面資料」。
/// BusinessDocument 只負責排版，不知道自己印的是報價單還是請款單；
/// 差別全部由這個 Model 決定（標題、欄位名稱、備註、簽章欄）。
/// </summary>
public record BusinessDocumentModel(
    string Title,
    string NumberLabel,
    string Number,
    string DateLabel,
    DateOnly Date,
    List<LabeledValue> ExtraFields,
    PartyInfo Company,
    PartyInfo Customer,
    List<DocumentLine> Lines,
    decimal Subtotal,
    decimal Tax,
    decimal Total,
    List<LabeledAmount> ExtraTotals,
    List<string> Notes,
    string LeftSignatureLabel,
    string RightSignatureLabel,
    int MinTableRows);
