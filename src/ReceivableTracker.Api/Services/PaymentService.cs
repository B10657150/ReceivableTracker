using ReceivableTracker.Api.DTOs;
using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Exceptions;
using ReceivableTracker.Api.Repositories;

namespace ReceivableTracker.Api.Services;

public class PaymentService : IPaymentService
{
    private readonly IInvoiceRepository _invoiceRepo;
    private readonly IPaymentRepository _paymentRepo;
    private readonly TimeProvider _timeProvider;

    public PaymentService(
        IInvoiceRepository invoiceRepo,
        IPaymentRepository paymentRepo,
        TimeProvider timeProvider)
    {
        _invoiceRepo = invoiceRepo;
        _paymentRepo = paymentRepo;
        _timeProvider = timeProvider;
    }

    public async Task<InvoiceDto> AddPaymentAsync(int invoiceId, AddPaymentRequest request)
    {
        var invoice = await GetInvoiceOrThrowAsync(invoiceId);

        if (invoice.Status == InvoiceStatus.Draft)
            throw new BusinessRuleException("草稿尚未開立，不能收款。");

        if (invoice.Status == InvoiceStatus.Void)
            throw new BusinessRuleException("已作廢的請款單不能收款。");

        var today = _timeProvider.Today();
        var paidDate = request.PaidDate ?? today;

        if (paidDate > today)
            throw new BusinessRuleException("收款日期不可晚於今天。");

        if (paidDate < invoice.IssueDate)
            throw new BusinessRuleException("收款日期不可早於請款單開立日。");

        var balance = invoice.Total - invoice.Payments.Sum(p => p.Amount);

        if (balance <= 0)
            throw new BusinessRuleException("此請款單已經收清，不能再收款。");

        if (request.Amount > balance)
            throw new BusinessRuleException(
                $"收款金額 {request.Amount:N0} 元超過未收金額 {balance:N0} 元。");

        invoice.Payments.Add(new Payment
        {
            Invoice = invoice,
            InvoiceId = invoice.Id,
            PaidDate = paidDate,
            Amount = request.Amount,
            Method = request.Method,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            CreatedAt = DateTime.UtcNow
        });

        await _invoiceRepo.SaveChangesAsync();
        return InvoiceMapper.ToDto(invoice, today);
    }

    public async Task<List<PaymentDto>> GetPaymentsAsync(int invoiceId)
    {
        var invoice = await GetInvoiceOrThrowAsync(invoiceId);

        return invoice.Payments
            .OrderBy(p => p.PaidDate)
            .ThenBy(p => p.Id)
            .Select(InvoiceMapper.ToPaymentDto)
            .ToList();
    }

    public async Task DeletePaymentAsync(int paymentId)
    {
        var payment = await _paymentRepo.GetByIdWithInvoiceAsync(paymentId)
            ?? throw new NotFoundException($"找不到收款紀錄（Id = {paymentId}）。");

        if (payment.Invoice.Status != InvoiceStatus.Issued)
            throw new BusinessRuleException("只有已開立的請款單可以刪除收款紀錄。");

        _paymentRepo.Remove(payment);
        await _paymentRepo.SaveChangesAsync();
    }

    private async Task<Invoice> GetInvoiceOrThrowAsync(int id) =>
        await _invoiceRepo.GetByIdWithDetailsAsync(id)
        ?? throw new NotFoundException($"找不到請款單（Id = {id}）。");
}
