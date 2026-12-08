using MDMS.Domain.Entities;

namespace MDMS.Application.Interfaces;

public interface IPaymentRepository
{
    Task<Bill?> GetBillWithPaymentsAsync(Guid billId);

    Task<List<Payment>> GetByBillIdAsync(Guid billId);

    Task RecordPaymentAndUpdateBillAsync(Payment payment, Bill bill);
}
