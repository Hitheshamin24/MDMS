using MDMS.Application.Common;
using MDMS.Application.DTOs.Payments;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace MDMS.Application.Services;

public class PaymentService : IPaymentService
{
    private readonly IPaymentRepository _paymentRepository;
    private readonly IAuditLogService _auditLogService;
    private readonly ILogger<PaymentService> _logger;

    public PaymentService(
        IPaymentRepository paymentRepository,
        IAuditLogService auditLogService,
        ILogger<PaymentService> logger)
    {
        _paymentRepository = paymentRepository;
        _auditLogService = auditLogService;
        _logger = logger;
    }

    public async Task<ServiceResult<PaymentDto>> ProcessMockPaymentAsync(
        Guid billId,
        MockPaymentRequest request,
        Guid? actorUserId,
        UserRole actorRole)
    {
        if (actorRole != UserRole.Customer)
        {
            return ServiceResult<PaymentDto>.Failure(
                "Only customers can pay their own bills.",
                ServiceErrorType.Forbidden);
        }

        if (actorUserId is not Guid customerId || customerId == Guid.Empty)
        {
            return ServiceResult<PaymentDto>.Failure(
                "Authenticated customer ID is required.",
                ServiceErrorType.Forbidden);
        }

        if (!Enum.IsDefined(typeof(PaymentMethod), request.Method))
        {
            return ServiceResult<PaymentDto>.Failure(
                "Invalid payment method. Supported methods are UPI, Card, NetBanking, and Wallet.",
                ServiceErrorType.Validation);
        }

        var bill = await _paymentRepository.GetBillWithPaymentsAsync(billId);
        if (bill is null)
        {
            return ServiceResult<PaymentDto>.Failure(
                "Bill not found.",
                ServiceErrorType.NotFound);
        }

        if (bill.CustomerId != customerId)
        {
            return ServiceResult<PaymentDto>.Failure(
                "You are only permitted to pay your own bills.",
                ServiceErrorType.Forbidden);
        }

        var alreadyPaidAmount = Math.Round(
            bill.Payments.Where(p => p.Status == PaymentStatus.Succeeded).Sum(p => p.Amount),
            2);

        if (bill.Status == BillStatus.Paid || alreadyPaidAmount >= bill.Amount)
        {
            return ServiceResult<PaymentDto>.Failure(
                "This bill has already been paid.",
                ServiceErrorType.Conflict);
        }

        var remainingBalance = Math.Round(bill.Amount - alreadyPaidAmount, 2);
        var payAmount = request.Amount.HasValue
            ? Math.Round(request.Amount.Value, 2, MidpointRounding.AwayFromZero)
            : remainingBalance;

        if (payAmount <= 0)
        {
            return ServiceResult<PaymentDto>.Failure(
                "Payment amount must be greater than zero.",
                ServiceErrorType.Validation);
        }

        if (payAmount > remainingBalance)
        {
            return ServiceResult<PaymentDto>.Failure(
                $"Payment amount ({payAmount:0.00}) cannot exceed the remaining balance ({remainingBalance:0.00}).",
                ServiceErrorType.Validation);
        }

        var now = DateTime.UtcNow;
        var reference = $"MOCK-{now:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

        var payment = new Payment
        {
            BillId = bill.Id,
            CustomerId = customerId,
            PaymentReference = reference,
            Amount = payAmount,
            Method = request.Method,
            Status = request.SimulateSuccess ? PaymentStatus.Succeeded : PaymentStatus.Failed,
            PaidAt = now,
            FailureReason = request.SimulateSuccess
                ? null
                : (string.IsNullOrWhiteSpace(request.FailureReason)
                    ? "Simulated payment gateway decline."
                    : request.FailureReason.Trim())
        };

        if (request.SimulateSuccess)
        {
            var newTotalPaid = Math.Round(alreadyPaidAmount + payAmount, 2);
            bill.Status = newTotalPaid >= bill.Amount ? BillStatus.Paid : BillStatus.PartiallyPaid;
            bill.UpdatedAt = now;
        }

        await _paymentRepository.RecordPaymentAndUpdateBillAsync(payment, bill);
        await _auditLogService.LogAsync(
            customerId,
            "MockPayment",
            "Bill",
            request.SimulateSuccess ? "Success" : "Failed");

        _logger.LogInformation(
            "Mock payment {PaymentReference} for bill {BillId} by customer {CustomerId} finished with status {PaymentStatus}. Bill status is now {BillStatus}.",
            payment.PaymentReference,
            bill.Id,
            customerId,
            payment.Status,
            bill.Status);

        var message = request.SimulateSuccess
            ? $"Payment {payment.PaymentReference} succeeded. Bill status is now {bill.Status}."
            : $"Payment {payment.PaymentReference} failed: {payment.FailureReason}";

        return ServiceResult<PaymentDto>.Success(MapToDto(payment, bill.Status, message));
    }

    public async Task<ServiceResult<List<PaymentDto>>> GetByBillIdAsync(
        Guid billId,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        var bill = await _paymentRepository.GetBillWithPaymentsAsync(billId);
        if (bill is null)
        {
            return ServiceResult<List<PaymentDto>>.Failure(
                "Bill not found.",
                ServiceErrorType.NotFound);
        }

        if (actorRole == UserRole.Customer)
        {
            if (actorUserId != bill.CustomerId)
            {
                return ServiceResult<List<PaymentDto>>.Failure(
                    "You are only permitted to view payments for your own bills.",
                    ServiceErrorType.Forbidden);
            }
        }
        else if (actorRole == UserRole.ZoneAdmin)
        {
            if (actorZoneId is not Guid zoneId || bill.Meter?.ZoneId != zoneId)
            {
                return ServiceResult<List<PaymentDto>>.Failure(
                    "ZoneAdmins can only view payments for meters in their assigned zone.",
                    ServiceErrorType.Forbidden);
            }
        }
        else if (actorRole != UserRole.EnterpriseAdmin)
        {
            return ServiceResult<List<PaymentDto>>.Failure(
                "Forbidden.",
                ServiceErrorType.Forbidden);
        }

        var payments = await _paymentRepository.GetByBillIdAsync(billId);
        var dtos = payments
            .Select(p => MapToDto(p, bill.Status, p.Status == PaymentStatus.Succeeded ? "Succeeded" : (p.FailureReason ?? "Failed")))
            .ToList();

        return ServiceResult<List<PaymentDto>>.Success(dtos);
    }

    private static PaymentDto MapToDto(Payment payment, BillStatus billStatus, string message)
    {
        return new PaymentDto
        {
            Id = payment.Id,
            BillId = payment.BillId,
            CustomerId = payment.CustomerId,
            PaymentReference = payment.PaymentReference,
            Amount = payment.Amount,
            Method = payment.Method,
            Status = payment.Status,
            PaidAt = payment.PaidAt,
            FailureReason = payment.FailureReason,
            BillStatus = billStatus,
            Message = message
        };
    }
}
