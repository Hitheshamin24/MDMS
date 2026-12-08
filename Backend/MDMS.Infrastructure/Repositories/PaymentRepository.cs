using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MDMS.Infrastructure.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly ApplicationDbContext _context;

    public PaymentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Bill?> GetBillWithPaymentsAsync(Guid billId)
    {
        return await _context.Bills
            .Include(b => b.Meter)
            .Include(b => b.Payments)
            .FirstOrDefaultAsync(b => b.Id == billId);
    }

    public async Task<List<Payment>> GetByBillIdAsync(Guid billId)
    {
        return await _context.Payments
            .Where(p => p.BillId == billId)
            .OrderByDescending(p => p.PaidAt)
            .AsNoTracking()
            .ToListAsync();
    }

    public async Task RecordPaymentAndUpdateBillAsync(Payment payment, Bill bill)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();

        await _context.Payments.AddAsync(payment);
        _context.Bills.Update(bill);

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();
    }
}
