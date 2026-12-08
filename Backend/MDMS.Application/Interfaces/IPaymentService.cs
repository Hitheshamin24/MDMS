using MDMS.Application.Common;
using MDMS.Application.DTOs.Payments;
using MDMS.Domain.Enums;

namespace MDMS.Application.Interfaces;

public interface IPaymentService
{
    Task<ServiceResult<PaymentDto>> ProcessMockPaymentAsync(
        Guid billId,
        MockPaymentRequest request,
        Guid? actorUserId,
        UserRole actorRole);

    Task<ServiceResult<List<PaymentDto>>> GetByBillIdAsync(
        Guid billId,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId);
}
