using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Payments;

public class PaymentDto
{
    public Guid Id { get; set; }

    public Guid BillId { get; set; }

    public Guid CustomerId { get; set; }

    public string PaymentReference { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; }

    public PaymentStatus Status { get; set; }

    public DateTime PaidAt { get; set; }

    public string? FailureReason { get; set; }

    public BillStatus BillStatus { get; set; }

    public string Message { get; set; } = string.Empty;
}
