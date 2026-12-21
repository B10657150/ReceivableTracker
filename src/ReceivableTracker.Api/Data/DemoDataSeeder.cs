using Microsoft.EntityFrameworkCore;
using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Services;

namespace ReceivableTracker.Api.Data;

/// <summary>
/// 產生一間水電行過去 6 個月的示範資料，給作品集截圖和 Demo 用。
///
/// 重點：
/// 1. 全部透過 Service 建立，所以單號、金額、收款規則都和正式操作一樣。
/// 2. 日期以「今天」為基準往回推，不管哪天執行，畫面都有逾期、即將到期、各帳齡區間。
/// 3. 亂數用固定種子，同一天執行兩次會得到一樣的資料。
///
/// 執行方式（在 src/ReceivableTracker.Api）：
///   dotnet run -- --seed           資料庫是空的才會建立
///   dotnet run -- --seed --reset   先清空所有資料再建立
/// </summary>
public class DemoDataSeeder
{
    private readonly AppDbContext _db;
    private readonly ICustomerService _customerService;
    private readonly IInvoiceService _invoiceService;
    private readonly IPaymentService _paymentService;
    private readonly IQuoteService _quoteService;
    private readonly IReportService _reportService;
    private readonly TimeProvider _timeProvider;

    private readonly Random _rng = new(2026);

    public DemoDataSeeder(
        AppDbContext db,
        ICustomerService customerService,
        IInvoiceService invoiceService,
        IPaymentService paymentService,
        IQuoteService quoteService,
        IReportService reportService,
        TimeProvider timeProvider)
    {
        _db = db;
        _customerService = customerService;
        _invoiceService = invoiceService;
        _paymentService = paymentService;
        _quoteService = quoteService;
        _reportService = reportService;
        _timeProvider = timeProvider;
    }

    // ───────── 付款習慣 ─────────

    private enum PayerType
    {
        Prompt,       // 準時：到期前付清
        Installment,  // 分期：先付一半，到期前後付尾款
        Late,         // 拖款：到期後 10～75 天才付
        BadDebt,      // 呆帳：幾乎不付
        Mixed         // 每張不一定
    }

    private record CustomerProfile(SaveCustomerRequest Customer, PayerType Payer, double InvoicesPerMonth, bool OnlyOldInvoices = false);

    private static readonly CustomerProfile[] Profiles =
    {
        new(new() { Name = "宏達建設股份有限公司", ContactName = "林經理", Phone = "02-2758-1234", TaxId = "24536871", PaymentTermsDays = 60, Address = "台北市信義區松仁路 58 號 12 樓" }, PayerType.Late, 1.3),
        new(new() { Name = "信義裝潢工程行", ContactName = "張師傅", Phone = "0912-345-678", TaxId = "53817264", PaymentTermsDays = 30, Address = "台北市信義區吳興街 220 巷 5 號" }, PayerType.Installment, 1.2),
        new(new() { Name = "永和社區管理委員會", ContactName = "黃主委", Phone = "02-2921-5566", TaxId = "41027395", PaymentTermsDays = 30, Address = "新北市永和區中正路 300 號" }, PayerType.Prompt, 0.8),
        new(new() { Name = "遠揚物業管理顧問", ContactName = "吳專員", Phone = "02-2311-8899", TaxId = "86209154", PaymentTermsDays = 45, Address = "台北市中正區忠孝西路一段 50 號 9 樓" }, PayerType.Mixed, 1.0),
        new(new() { Name = "和平國小總務處", ContactName = "李組長", Phone = "02-2733-0011", TaxId = "70316582", PaymentTermsDays = 60, Address = "台北市大安區臥龍街 100 號" }, PayerType.Prompt, 0.5),
        new(new() { Name = "青田咖啡", ContactName = "周老闆", Phone = "02-2391-7788", TaxId = "92451036", PaymentTermsDays = 30, Address = "台北市大安區青田街 8 巷 3 號" }, PayerType.Mixed, 0.6),
        new(new() { Name = "晨光早餐店", ContactName = "陳老闆娘", Phone = "0921-556-778", PaymentTermsDays = 15, Address = "台北市大安區和平東路三段 15 號" }, PayerType.Prompt, 0.5),
        new(new() { Name = "大安區王公館", ContactName = "王先生", Phone = "0933-221-445", PaymentTermsDays = 7, Address = "台北市大安區敦化南路二段 76 巷 12 號 3 樓" }, PayerType.Prompt, 0.35),
        new(new() { Name = "新北鋼構有限公司", ContactName = "鄭副理", Phone = "02-2995-3344", TaxId = "35782619", PaymentTermsDays = 90, Address = "新北市五股區五權路 21 號" }, PayerType.Late, 0.7),
        new(new() { Name = "鼎盛小吃部", ContactName = "劉老闆", Phone = "0955-889-001", PaymentTermsDays = 30, Address = "台北市萬華區西園路一段 188 號" }, PayerType.BadDebt, 0.8, OnlyOldInvoices: true),
    };

    // ───────── 水電行常見品項（說明, 單位, 單價, 數量下限, 數量上限）─────────

    private static readonly (string Description, string Unit, decimal UnitPrice, int MinQty, int MaxQty)[] Catalog =
    {
        ("浴室給排水管線更新", "式", 18000, 1, 1),
        ("廚房給排水管線更新", "式", 12000, 1, 1),
        ("熱水器安裝（含拆舊）", "台", 4500, 1, 2),
        ("漏水檢測", "次", 2500, 1, 1),
        ("壁內漏水修繕", "處", 6500, 1, 2),
        ("配電盤更換", "組", 15000, 1, 1),
        ("插座迴路增設", "迴", 3200, 1, 6),
        ("冷氣專用迴路", "迴", 5500, 1, 4),
        ("LED 燈具安裝", "盞", 800, 4, 20),
        ("馬桶更換（含安裝）", "組", 6800, 1, 2),
        ("面盆龍頭更換", "組", 3500, 1, 3),
        ("水塔清洗", "座", 3500, 1, 2),
        ("抽水馬達更換", "台", 9800, 1, 1),
        ("弱電網路配線", "式", 7000, 1, 1),
        ("工資（每工）", "工", 3000, 1, 6),
    };

    private static readonly string[] JobNotes =
    {
        "住宅浴室翻修", "店面水電配置", "公共區域照明更新", "頂樓水塔保養", "辦公室插座增設",
        "廚房漏水修繕", "老屋電線更新", "地下室抽水設備", "教室冷氣迴路", "例行保養"
    };

    // ───────── 主流程 ─────────

    public async Task SeedAsync(bool reset)
    {
        if (reset)
        {
            await ClearAsync();
            Console.WriteLine("已清空所有資料。");
        }
        else if (await _db.Customers.AnyAsync())
        {
            throw new InvalidOperationException("資料庫已經有資料。要清空後重建，請改用：dotnet run -- --seed --reset");
        }

        var today = _timeProvider.Today();

        // 1. 建立客戶
        var customers = new List<(CustomerDto Customer, CustomerProfile Profile)>();
        foreach (var profile in Profiles)
        {
            var created = await _customerService.CreateAsync(profile.Customer);
            customers.Add((created, profile));
        }

        // 2. 先規劃所有請款單，再依開立日排序建立，單號才會照時間順序
        var plans = PlanInvoices(customers, today).OrderBy(p => p.IssueDate).ToList();
        MarkSpecialCases(plans, today);

        var invoiceCount = 0;
        var paymentCount = 0;

        foreach (var plan in plans)
        {
            var draft = await _invoiceService.CreateDraftAsync(new SaveInvoiceRequest
            {
                CustomerId = plan.Customer.Id,
                IssueDate = plan.IssueDate,
                IncludeTax = true,
                Note = plan.Note,
                Items = plan.Items
            });
            invoiceCount++;

            if (plan.KeepAsDraft)
                continue;

            var issued = await _invoiceService.IssueAsync(draft.Id);

            if (plan.Void)
            {
                await _invoiceService.VoidAsync(issued.Id);
                continue;
            }

            foreach (var (date, amount) in PlanPayments(plan.Payer, issued, today))
            {
                await _paymentService.AddPaymentAsync(issued.Id, new AddPaymentRequest
                {
                    PaidDate = date,
                    Amount = amount,
                    Method = PickMethod(amount),
                    Note = null
                });
                paymentCount++;
            }
        }

        // 3. 報價單：各種狀態都有一些，其中一張接受後轉成請款單
        var quoteCount = await SeedQuotesAsync(customers.Select(c => c.Customer).ToList(), today);

        // 4. 印出結果，方便確認
        var summary = await _reportService.GetSummaryAsync(7);
        var aging = await _reportService.GetAgingAsync(today);

        Console.WriteLine();
        Console.WriteLine($"示範資料建立完成（基準日 {today:yyyy-MM-dd}）");
        Console.WriteLine($"  客戶      {customers.Count} 位");
        Console.WriteLine($"  請款單    {invoiceCount} 張");
        Console.WriteLine($"  收款紀錄  {paymentCount} 筆");
        Console.WriteLine($"  報價單    {quoteCount} 張");
        Console.WriteLine();
        Console.WriteLine($"  未收總額  {summary.TotalReceivable,12:N0}（{summary.OpenInvoiceCount} 張）");
        Console.WriteLine($"  逾期未收  {summary.OverdueAmount,12:N0}（{summary.OverdueInvoiceCount} 張）");
        Console.WriteLine($"  7 天內到期 {summary.DueSoonAmount,11:N0}（{summary.DueSoonInvoiceCount} 張）");
        Console.WriteLine($"  本月已收  {summary.CollectedThisMonth,12:N0}");
        Console.WriteLine();
        Console.WriteLine("  帳齡：未到期 {0:N0}｜1–30 天 {1:N0}｜31–60 天 {2:N0}｜61–90 天 {3:N0}｜90 天以上 {4:N0}",
            aging.Totals.NotDue, aging.Totals.Days1To30, aging.Totals.Days31To60, aging.Totals.Days61To90, aging.Totals.Over90);
    }

    /// <summary>
    /// 建立 8 張報價單：草稿 2、已送出 2（其中 1 張已過期）、已拒絕 1、已接受 3（其中 1 張轉成請款單草稿）
    /// </summary>
    private async Task<int> SeedQuotesAsync(List<CustomerDto> customers, DateOnly today)
    {
        var plans = new (int DaysAgo, QuoteStatus Status, bool Convert)[]
        {
            (2, QuoteStatus.Draft, false),
            (5, QuoteStatus.Draft, false),
            (8, QuoteStatus.Sent, false),
            (45, QuoteStatus.Sent, false),       // 超過 30 天沒回覆 → 已過期
            (20, QuoteStatus.Rejected, false),
            (25, QuoteStatus.Accepted, false),
            (15, QuoteStatus.Accepted, false),
            (10, QuoteStatus.Accepted, true),    // 接受後轉成請款單
        };

        foreach (var (daysAgo, status, convert) in plans)
        {
            var customer = customers[_rng.Next(customers.Count)];
            var quote = await _quoteService.CreateDraftAsync(new SaveQuoteRequest
            {
                CustomerId = customer.Id,
                QuoteDate = today.AddDays(-daysAgo),
                ValidDays = 30,
                IncludeTax = true,
                Note = JobNotes[_rng.Next(JobNotes.Length)],
                Items = PickItems()
            });

            if (status == QuoteStatus.Draft)
                continue;

            await _quoteService.SendAsync(quote.Id);

            if (status == QuoteStatus.Accepted)
                await _quoteService.AcceptAsync(quote.Id);
            else if (status == QuoteStatus.Rejected)
                await _quoteService.RejectAsync(quote.Id);

            if (convert)
                await _quoteService.ConvertToInvoiceAsync(quote.Id);
        }

        return plans.Length;
    }

    /// <summary>清空所有資料，並讓 Id 從 1 重新開始</summary>
    private Task ClearAsync() =>
        _db.Database.ExecuteSqlRawAsync(
            "TRUNCATE TABLE quote_items, quotes, payments, invoice_items, invoices, customers RESTART IDENTITY CASCADE;");

    // ───────── 規劃請款單 ─────────

    private class InvoicePlan
    {
        public CustomerDto Customer { get; init; } = null!;
        public PayerType Payer { get; init; }
        public DateOnly IssueDate { get; init; }
        public string Note { get; init; } = string.Empty;
        public List<InvoiceItemRequest> Items { get; init; } = new();
        public bool KeepAsDraft { get; set; }
        public bool Void { get; set; }
    }

    private IEnumerable<InvoicePlan> PlanInvoices(
        List<(CustomerDto Customer, CustomerProfile Profile)> customers, DateOnly today)
    {
        var thisMonth = new DateOnly(today.Year, today.Month, 1);

        for (var monthsAgo = 6; monthsAgo >= 0; monthsAgo--)
        {
            var monthStart = thisMonth.AddMonths(-monthsAgo);
            var daysInMonth = DateTime.DaysInMonth(monthStart.Year, monthStart.Month);

            foreach (var (customer, profile) in customers)
            {
                // 呆帳客戶只有 3 個月以前的單，才會落在 61–90、90 天以上
                if (profile.OnlyOldInvoices && monthsAgo < 3)
                    continue;

                var count = (int)profile.InvoicesPerMonth + (_rng.NextDouble() < profile.InvoicesPerMonth % 1 ? 1 : 0);

                for (var n = 0; n < count; n++)
                {
                    var issueDate = monthStart.AddDays(_rng.Next(daysInMonth));
                    if (issueDate > today)
                        issueDate = today;

                    yield return new InvoicePlan
                    {
                        Customer = customer,
                        Payer = profile.Payer,
                        IssueDate = issueDate,
                        Note = JobNotes[_rng.Next(JobNotes.Length)],
                        Items = PickItems()
                    };
                }
            }
        }

        // 亂數不一定剛好落在「逾期 61–90 天」，替呆帳客戶固定補一張逾期約 75 天的單，
        // 確保帳齡分析每個區間都有金額
        foreach (var (customer, _) in customers.Where(c => c.Profile.OnlyOldInvoices))
        {
            yield return new InvoicePlan
            {
                Customer = customer,
                Payer = PayerType.BadDebt,
                IssueDate = today.AddDays(-(customer.PaymentTermsDays + 75)),
                Note = "店面排水管線更新",
                Items = PickItems()
            };
        }
    }

    private List<InvoiceItemRequest> PickItems()
    {
        var itemCount = _rng.Next(1, 5);

        return Catalog
            .OrderBy(_ => _rng.Next())
            .Take(itemCount)
            .Select(c => new InvoiceItemRequest
            {
                Description = c.Description,
                Unit = c.Unit,
                Quantity = _rng.Next(c.MinQty, c.MaxQty + 1),
                UnitPrice = c.UnitPrice
            })
            .ToList();
    }

    /// <summary>本月留兩張草稿、2～4 個月前作廢一張，讓各種狀態都看得到</summary>
    private void MarkSpecialCases(List<InvoicePlan> plans, DateOnly today)
    {
        var thisMonth = new DateOnly(today.Year, today.Month, 1);

        foreach (var draft in plans.Where(p => p.IssueDate >= thisMonth).TakeLast(2))
            draft.KeepAsDraft = true;

        var voidCandidate = plans.FirstOrDefault(p =>
            p.IssueDate >= thisMonth.AddMonths(-4) && p.IssueDate < thisMonth.AddMonths(-2) && !p.KeepAsDraft);
        if (voidCandidate is not null)
            voidCandidate.Void = true;
    }

    // ───────── 規劃收款 ─────────

    /// <summary>依付款習慣排出收款日與金額，只保留「今天以前」的收款</summary>
    private List<(DateOnly Date, decimal Amount)> PlanPayments(PayerType payer, InvoiceDto invoice, DateOnly today)
    {
        if (payer == PayerType.Mixed)
        {
            var roll = _rng.NextDouble();
            payer = roll < 0.5 ? PayerType.Prompt : roll < 0.8 ? PayerType.Installment : PayerType.Late;
        }

        var issue = invoice.IssueDate;
        var due = invoice.DueDate;
        var total = invoice.Total;
        var termDays = due.DayNumber - issue.DayNumber;

        var planned = payer switch
        {
            PayerType.Prompt => new List<(DateOnly, decimal)>
            {
                (issue.AddDays(_rng.Next(1, Math.Max(2, termDays))), total)
            },
            PayerType.Installment => SplitInHalf(total, issue.AddDays(_rng.Next(1, 8)), due.AddDays(_rng.Next(-5, 15))),
            PayerType.Late => new List<(DateOnly, decimal)>
            {
                (due.AddDays(_rng.Next(10, 76)), total)
            },
            PayerType.BadDebt => _rng.NextDouble() < 0.3
                ? new List<(DateOnly, decimal)> { (issue.AddDays(_rng.Next(10, 41)), RoundTo100(total * 0.2m)) }
                : new List<(DateOnly, decimal)>(),
            _ => new List<(DateOnly, decimal)>()
        };

        // 收款日不可早於開立日、不可晚於今天（還沒發生的收款就是「目前未收」）
        return planned
            .Select(p => (Date: p.Item1 < issue ? issue : p.Item1, Amount: p.Item2))
            .Where(p => p.Date <= today && p.Amount > 0)
            .OrderBy(p => p.Date)
            .ToList();
    }

    private static List<(DateOnly, decimal)> SplitInHalf(decimal total, DateOnly first, DateOnly second)
    {
        var half = RoundTo100(total / 2);
        return new List<(DateOnly, decimal)> { (first, half), (second, total - half) };
    }

    private static decimal RoundTo100(decimal value) =>
        Math.Round(value / 100, 0, MidpointRounding.AwayFromZero) * 100;

    /// <summary>小額多半付現，大額多半匯款，偶爾開支票</summary>
    private PaymentMethod PickMethod(decimal amount)
    {
        if (amount < 5000)
            return _rng.NextDouble() < 0.6 ? PaymentMethod.Cash : PaymentMethod.BankTransfer;

        return _rng.NextDouble() < 0.15 ? PaymentMethod.Check : PaymentMethod.BankTransfer;
    }
}
