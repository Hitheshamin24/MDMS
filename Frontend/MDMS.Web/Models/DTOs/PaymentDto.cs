namespace MDMS.Web.Models.DTOs;

public class PaymentDto
{
    public Guid Id { get; set; }
    public Guid BillId { get; set; }
    public Guid CustomerId { get; set; }
    public string PaymentReference { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int Method { get; set; }
    public int Status { get; set; }
    public DateTime PaidAt { get; set; }
    public string? FailureReason { get; set; }
    public int BillStatus { get; set; }
    public string Message { get; set; } = string.Empty;
}
