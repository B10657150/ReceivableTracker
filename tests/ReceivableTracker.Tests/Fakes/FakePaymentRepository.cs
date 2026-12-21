using ReceivableTracker.Api.Entities;
using ReceivableTracker.Api.Repositories;

namespace ReceivableTracker.Tests.Fakes;

public class FakePaymentRepository : IPaymentRepository
{
    private readonly InMemoryStore _store;

    public FakePaymentRepository(InMemoryStore store)
    {
        _store = store;
    }

    public Task<Payment?> GetByIdWithInvoiceAsync(int id)
    {
        var payment = _store.Invoices
            .SelectMany(i => i.Payments)
            .FirstOrDefault(p => p.Id == id);
        return Task.FromResult(payment);
    }

    public void Remove(Payment payment) =>
        payment.Invoice.Payments.Remove(payment);

    public Task SaveChangesAsync()
    {
        _store.SaveChanges();
        return Task.CompletedTask;
    }
}
