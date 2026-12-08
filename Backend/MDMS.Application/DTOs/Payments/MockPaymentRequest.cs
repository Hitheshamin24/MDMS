using System.ComponentModel.DataAnnotations;
using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Payments;

public class MockPaymentRequest
{
    [Required]
    public PaymentMethod Method { get; set; } = PaymentMethod.UPI;

    public bool SimulateSuccess { get; set; } = true;

    [Range(0.01, 100000000, ErrorMessage = "Payment amount must be greater than zero.")]
    public decimal? Amount { get; set; }

    [MaxLength(256)]
    public string? FailureReason { get; set; }
}
