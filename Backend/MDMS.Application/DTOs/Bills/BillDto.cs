using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Bills;

public class BillDto
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }

    public string? CustomerName { get; set; }

    public Guid MeterId { get; set; }

    public string? MeterNumber { get; set; }

    public DateTime BillingMonth { get; set; }

    public decimal? TotalConsumption { get; set; }

    public decimal Amount { get; set; }

    public DateTime DueDate { get; set; }

    public BillStatus Status { get; set; }
}