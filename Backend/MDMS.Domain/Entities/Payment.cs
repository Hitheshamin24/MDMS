using MDMS.Domain.Common;
using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public class Payment : BaseEntity
{
    public Guid BillId { get; set; }

    public Guid CustomerId { get; set; }

    public string PaymentReference { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public PaymentMethod Method { get; set; }

    public PaymentStatus Status { get; set; }

    public DateTime PaidAt { get; set; } = DateTime.UtcNow;

    public string? FailureReason { get; set; }

    // Navigation properties
    public Bill Bill { get; set; } = null!;

    public User Customer { get; set; } = null!;
}
