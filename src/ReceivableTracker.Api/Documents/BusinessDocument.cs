using System.Globalization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace ReceivableTracker.Api.Documents;

/// <summary>
/// 報價單／請款單共用的 PDF 版型（A4）：
///
///  ┌──────────────────────────────────────────┐
///  │            報 價 單 ／ 請 款 單           │
///  │ ┌───────────────┐  ┌───────────────────┐ │
///  │ │   公司名稱     │  │ 編號 / 日期 / 期限 │ │
///  │ └───────────────┘  └───────────────────┘ │
///  │  公司資料              客戶資料          │
///  │ ┌──────────────────────────────────────┐ │
///  │ │ 項目內容 │ 數量 │ 單價 │ 費用  (黑底) │ │
///  │ │ ...                                  │ │
///  │ │                合計 / 5% 稅金 / 總計  │ │
///  │ └──────────────────────────────────────┘ │
///  │ ┌ 合作備註 ────────────────────────────┐ │
///  │  專案負責人簽章          客戶簽章        │
///  └──────────────────────────────────────────┘
///
/// 只負責排版，不計算金額；金額都由 Model 傳進來。
/// </summary>
public class BusinessDocument(BusinessDocumentModel m) : IDocument
{
    // 用 InvariantCulture：千分位「1,234」、日期「2026/12/21」，部署到任何主機結果都一樣
    private static readonly CultureInfo Tw = CultureInfo.InvariantCulture;

    private const float RowHeight = 20;

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(28);
            page.DefaultTextStyle(style => style.FontFamily("Noto Sans TC").FontSize(10));

            page.Content().Border(1).Padding(18).Column(column =>
            {
                column.Spacing(12);
                column.Item().AlignCenter().Text(m.Title).FontSize(18).Bold();
                column.Item().Element(ComposeHeader);
                column.Item().Element(ComposeParties);
                column.Item().Element(ComposeLines);
                // 備註和簽章綁在一起：放不下就整塊移到下一頁，不會只剩簽章孤零零在後面
                column.Item().ShowEntire().Column(bottom =>
                {
                    bottom.Spacing(12);
                    bottom.Item().Element(ComposeNotes);
                    bottom.Item().Element(ComposeSignatures);
                });
            });

            page.Footer()
                .PaddingTop(6)
                .AlignCenter()
                .DefaultTextStyle(s => s.FontSize(8).FontColor(Colors.Grey.Darken1))
                .Text(text =>
            {
                text.Span($"{m.Number}　第 ");
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
                text.Span(" 頁");
            });
        });
    }

    // ① 公司名稱框 + 編號／日期框
    private void ComposeHeader(IContainer container)
    {
        container.Row(row =>
        {
            row.RelativeItem()
                .Border(1)
                .Background(Colors.Grey.Lighten4)
                .MinHeight(56)
                .AlignCenter()
                .AlignMiddle()
                .Text(m.Company.Name).FontSize(16).Bold();

            row.ConstantItem(24);

            row.RelativeItem().Border(1).Column(column =>
            {
                var fields = new List<LabeledValue>
                {
                    new(m.NumberLabel, m.Number),
                    new(m.DateLabel, m.Date.ToString("yyyy/MM/dd", Tw))
                };
                fields.AddRange(m.ExtraFields);

                for (var i = 0; i < fields.Count; i++)
                {
                    var field = fields[i];
                    var item = column.Item();
                    if (i < fields.Count - 1)
                        item = item.BorderBottom(1);

                    item.PaddingVertical(5).PaddingHorizontal(10).Row(r =>
                    {
                        r.ConstantItem(72).Text(field.Label).Bold();
                        r.RelativeItem().Text(field.Value);
                    });
                }
            });
        });
    }

    // ②③ 公司資料／客戶資料
    private void ComposeParties(IContainer container)
    {
        container.Row(row =>
        {
            row.RelativeItem().Element(c => ComposeParty(c, "公司資料", m.Company));
            row.ConstantItem(24);
            row.RelativeItem().Element(c => ComposeParty(c, "客戶資料", m.Customer));
        });
    }

    private static void ComposeParty(IContainer container, string heading, PartyInfo p)
    {
        container.Column(column =>
        {
            column.Spacing(2);
            column.Item().PaddingBottom(2).Text(heading).FontSize(12).Bold();
            column.Item().Text($"公司名稱：{p.Name}");
            if (!string.IsNullOrWhiteSpace(p.TaxId))
                column.Item().Text($"統一編號：{p.TaxId}");
            column.Item().Text($"聯絡人：{p.ContactName}");
            column.Item().Text($"聯絡信箱：{p.Email}");
            column.Item().Text($"聯絡電話：{p.Phone}");
            column.Item().Text($"聯絡地址：{p.Address}");
        });
    }

    // ④ 品項表格 + 合計
    private void ComposeLines(IContainer container)
    {
        container.Border(1).Table(table =>
        {
            table.ColumnsDefinition(columns =>
            {
                columns.RelativeColumn(5);
                columns.RelativeColumn(1.4f);
                columns.RelativeColumn(1.6f);
                columns.RelativeColumn(1.8f);
            });

            // 跨頁時標題列會自動重複
            table.Header(header =>
            {
                header.Cell().Element(HeaderCell).AlignCenter().Text("項目內容");
                header.Cell().Element(HeaderCell).AlignCenter().Text("數量");
                header.Cell().Element(HeaderCell).AlignCenter().Text("單價");
                header.Cell().Element(HeaderCell).AlignCenter().Text("費用");
            });

            foreach (var line in m.Lines)
            {
                var qty = $"{line.Quantity.ToString("0.##", Tw)} {line.Unit}".Trim();

                table.Cell().Element(BodyCell).Text(line.Description);
                table.Cell().Element(BodyCell).AlignRight().Text(qty);
                table.Cell().Element(BodyCell).AlignRight().Text(Money(line.UnitPrice));
                table.Cell().Element(AmountCell).AlignRight().Text(Money(line.Amount));
            }

            // 補空白列，讓表格高度固定，看起來像紙本表單
            for (var i = m.Lines.Count; i < m.MinTableRows; i++)
            {
                table.Cell().Element(BodyCell).Text(string.Empty);
                table.Cell().Element(BodyCell).Text(string.Empty);
                table.Cell().Element(BodyCell).Text(string.Empty);
                table.Cell().Element(AmountCell).Text(string.Empty);
            }

            var totals = new List<LabeledAmount>
            {
                new("合計 Subtotal", m.Subtotal),
                new("5% 稅金 VAT", m.Tax),
                new("總計 Total", m.Total, Highlight: m.ExtraTotals.Count == 0)
            };
            totals.AddRange(m.ExtraTotals);

            for (var i = 0; i < totals.Count; i++)
            {
                var t = totals[i];
                var isFirst = i == 0;

                table.Cell().ColumnSpan(3).Element(c => TotalCell(c, isFirst, borderLeft: false)).AlignCenter().Text(t.Label);

                var value = table.Cell().Element(c => TotalCell(c, isFirst, borderLeft: true)).AlignRight();
                if (t.Highlight)
                    value.Text($"NT$ {Money(t.Amount)}").Bold().FontSize(11);
                else
                    value.Text(Money(t.Amount));
            }
        });
    }

    private static IContainer HeaderCell(IContainer c) =>
        c.Background(Colors.Black)
         .PaddingVertical(6)
         .PaddingHorizontal(6)
         .DefaultTextStyle(s => s.FontColor(Colors.White).Bold().FontSize(11));

    private static IContainer BodyCell(IContainer c) =>
        c.BorderBottom(0.5f)
         .BorderColor(Colors.Grey.Lighten1)
         .MinHeight(RowHeight)
         .PaddingHorizontal(6)
         .AlignMiddle();

    // 費用欄和左邊用直線隔開
    private static IContainer AmountCell(IContainer c) =>
        BodyCell(c.BorderLeft(1));

    private static IContainer TotalCell(IContainer c, bool isFirst, bool borderLeft)
    {
        if (isFirst)
            c = c.BorderTop(1);
        if (borderLeft)
            c = c.BorderLeft(1);

        return c.BorderBottom(0.5f)
                .BorderColor(Colors.Grey.Lighten1)
                .MinHeight(RowHeight)
                .PaddingHorizontal(6)
                .AlignMiddle();
    }

    // ⑤ 合作備註
    private void ComposeNotes(IContainer container)
    {
        container.Border(1).MinHeight(64).Padding(8).Column(column =>
        {
            column.Spacing(3);
            column.Item().Text("合作備註：").FontSize(9).Bold();

            for (var i = 0; i < m.Notes.Count; i++)
                column.Item().Text($"{i + 1}. {m.Notes[i]}").FontSize(9);
        });
    }

    // ⑥ 簽章
    private void ComposeSignatures(IContainer container)
    {
        container.PaddingTop(2).Row(row =>
        {
            row.RelativeItem().Element(c => ComposeSignature(c, m.LeftSignatureLabel));
            row.ConstantItem(48);
            row.RelativeItem().Element(c => ComposeSignature(c, m.RightSignatureLabel));
        });
    }

    private static void ComposeSignature(IContainer container, string label)
    {
        container.Column(column =>
        {
            column.Item().Text(label).FontSize(11);
            column.Item().Height(36);
            column.Item().LineHorizontal(1);
        });
    }

    private static string Money(decimal value) => value.ToString("N0", Tw);
}
