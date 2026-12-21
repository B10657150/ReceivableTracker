using Microsoft.EntityFrameworkCore;
using Npgsql;
using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Exceptions;
using ReceivableTracker.Api.Repositories;

namespace ReceivableTracker.Api.Services;

public class InvoiceService : IInvoiceService
{
    private readonly IInvoiceRepository _invoiceRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly TimeProvider _timeProvider;

    public InvoiceService(
        IInvoiceRepository invoiceRepo,
        ICustomerRepository customerRepo,
        TimeProvider timeProvider)
    {
        _invoiceRepo = invoiceRepo;
        _customerRepo = customerRepo;
        _timeProvider = timeProvider;
    }

    public async Task<List<InvoiceSummaryDto>> QueryAsync(InvoiceQuery query)
    {
        if (query.From.HasValue && query.To.HasValue && query.From > query.To)
            throw new BusinessRuleException("查詢起日不可晚於迄日。");

        var today = Today();
        var invoices = await _invoiceRepo.QueryAsync(query);

        IEnumerable<InvoiceSummaryDto> result = invoices.Select(i => InvoiceMapper.ToSummaryDto(i, today));

        // 收款狀態和逾期是算出來的，資料庫查不到，所以在這裡篩選
        if (query.PaymentStatus.HasValue)
            result = result.Where(x => x.PaymentStatus == query.PaymentStatus.Value);

        if (query.Overdue.HasValue)
            result = result.Where(x => x.IsOverdue == query.Overdue.Value);

        return result.ToList();
    }

    public async Task<InvoiceDto> GetByIdAsync(int id)
    {
        var invoice = await GetEntityOrThrowAsync(id);
        return ToDto(invoice);
    }

    public async Task<InvoiceDto> CreateDraftAsync(SaveInvoiceRequest request)
    {
        var customer = await _customerRepo.GetByIdAsync(request.CustomerId)
            ?? throw new BusinessRuleException($"客戶不存在（Id = {request.CustomerId}）。");

        var issueDate = request.IssueDate ?? Today();

        var invoice = new Invoice
        {
            Customer = customer,
            CustomerId = customer.Id,
            InvoiceNo = await GenerateInvoiceNoAsync(issueDate),
            Status = InvoiceStatus.Draft,
            CreatedAt = DateTime.UtcNow
        };

        ApplyContent(invoice, request, issueDate, customer.PaymentTermsDays);

        await _invoiceRepo.AddAsync(invoice);
        await SaveNewInvoiceAsync();

        return ToDto(invoice);
    }

    public async Task<InvoiceDto> UpdateDraftAsync(int id, SaveInvoiceRequest request)
    {
        var invoice = await GetEntityOrThrowAsync(id);
        EnsureStatus(invoice, InvoiceStatus.Draft, "只有草稿可以修改；已開立的請款單請作廢後重開。");

        if (invoice.CustomerId != request.CustomerId)
        {
            invoice.Customer = await _customerRepo.GetByIdAsync(request.CustomerId)
                ?? throw new BusinessRuleException($"客戶不存在（Id = {request.CustomerId}）。");
            invoice.CustomerId = request.CustomerId;
        }

        // 品項整批替換：舊的刪掉、新的加進來，比逐筆比對簡單也不容易出錯
        // 先 ToList() 複製一份，避免刪除時改到正在走訪的集合
        _invoiceRepo.RemoveItems(invoice.Items.ToList());
        invoice.Items.Clear();

        var issueDate = request.IssueDate ?? invoice.IssueDate;
        ApplyContent(invoice, request, issueDate, invoice.Customer.PaymentTermsDays);

        await _invoiceRepo.SaveChangesAsync();
        return ToDto(invoice);
    }

    public async Task DeleteDraftAsync(int id)
    {
        var invoice = await GetEntityOrThrowAsync(id);
        EnsureStatus(invoice, InvoiceStatus.Draft, "只有草稿可以刪除；已開立的請款單請改用作廢。");

        _invoiceRepo.Remove(invoice);
        await _invoiceRepo.SaveChangesAsync();
    }

    public async Task<InvoiceDto> IssueAsync(int id)
    {
        var invoice = await GetEntityOrThrowAsync(id);
        EnsureStatus(invoice, InvoiceStatus.Draft, "只有草稿可以開立。");

        if (invoice.Items.Count == 0)
            throw new BusinessRuleException("請款單沒有任何品項，無法開立。");

        invoice.Status = InvoiceStatus.Issued;
        await _invoiceRepo.SaveChangesAsync();
        return ToDto(invoice);
    }

    public async Task<InvoiceDto> VoidAsync(int id)
    {
        var invoice = await GetEntityOrThrowAsync(id);
        EnsureStatus(invoice, InvoiceStatus.Issued, "只有已開立的請款單可以作廢；草稿請直接刪除。");

        if (invoice.Payments.Count > 0)
            throw new BusinessRuleException("此請款單已有收款紀錄，不能作廢；請先刪除收款紀錄。");

        invoice.Status = InvoiceStatus.Void;
        await _invoiceRepo.SaveChangesAsync();
        return ToDto(invoice);
    }

    // ───────── 私有方法 ─────────

    private async Task<Invoice> GetEntityOrThrowAsync(int id) =>
        await _invoiceRepo.GetByIdWithDetailsAsync(id)
        ?? throw new NotFoundException($"找不到請款單（Id = {id}）。");

    private static void EnsureStatus(Invoice invoice, InvoiceStatus expected, string message)
    {
        if (invoice.Status != expected)
            throw new BusinessRuleException(message);
    }

    /// <summary>新增與修改共用：寫入日期、品項，並重新計算金額</summary>
    private static void ApplyContent(Invoice invoice, SaveInvoiceRequest r, DateOnly issueDate, int paymentTermsDays)
    {
        invoice.IssueDate = issueDate;
        invoice.DueDate = InvoiceCalculator.CalculateDueDate(issueDate, paymentTermsDays);
        invoice.Note = string.IsNullOrWhiteSpace(r.Note) ? null : r.Note.Trim();

        foreach (var item in r.Items)
        {
            invoice.Items.Add(new InvoiceItem
            {
                Description = item.Description.Trim(),
                Unit = string.IsNullOrWhiteSpace(item.Unit) ? null : item.Unit.Trim(),
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                Amount = InvoiceCalculator.CalculateItemAmount(item.Quantity, item.UnitPrice)
            });
        }

        invoice.Subtotal = invoice.Items.Sum(i => i.Amount);
        invoice.Tax = InvoiceCalculator.CalculateTax(invoice.Subtotal, r.IncludeTax);
        invoice.Total = invoice.Subtotal + invoice.Tax;
    }

    private async Task<string> GenerateInvoiceNoAsync(DateOnly issueDate)
    {
        var prefix = InvoiceCalculator.InvoiceNoPrefix(issueDate);
        var latest = await _invoiceRepo.GetLatestInvoiceNoAsync(prefix);
        return InvoiceCalculator.NextInvoiceNo(prefix, latest);
    }

    /// <summary>
    /// 兩個人同時建立請款單可能拿到同一個單號，
    /// 資料庫的唯一索引會擋下來；這裡只把「重複鍵」錯誤轉成清楚的訊息，
    /// 其他資料庫錯誤照常往外丟，交給 Middleware 處理。
    /// </summary>
    private async Task SaveNewInvoiceAsync()
    {
        try
        {
            await _invoiceRepo.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new BusinessRuleException("請款單號重複，請再送出一次。");
        }
    }

    private DateOnly Today() => _timeProvider.Today();

    private InvoiceDto ToDto(Invoice i) => InvoiceMapper.ToDto(i, Today());
}
