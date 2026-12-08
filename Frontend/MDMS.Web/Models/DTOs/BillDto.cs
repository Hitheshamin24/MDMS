namespace MDMS.Web.Models.DTOs;

public class BillDto
{
    public Guid Id { get; set; }

    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;

    public Guid MeterId { get; set; }
    public string MeterNumber { get; set; } = string.Empty;

    public DateTime BillingMonth { get; set; }
    public decimal? TotalConsumption { get; set; }
    public decimal Amount { get; set; }
    public DateTime DueDate { get; set; }

    public int Status { get; set; }
}