using Microsoft.EntityFrameworkCore;
using ReceivableTracker.Api.Data;
using ReceivableTracker.Api.Entities;

namespace ReceivableTracker.Api.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly AppDbContext _db;

    public PaymentRepository(AppDbContext db)
    {
        _db = db;
    }

    public Task<Payment?> GetByIdWithInvoiceAsync(int id) =>
        _db.Payments
            .Include(p => p.Invoice)
            .FirstOrDefaultAsync(p => p.Id == id);

    public void Remove(Payment payment) =>
        _db.Payments.Remove(payment);

    public Task SaveChangesAsync() => _db.SaveChangesAsync();
}
