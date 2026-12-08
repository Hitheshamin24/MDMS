using MDMS.Domain.Common;
using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public class Bill : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Guid MeterId { get; set; }
    public DateTime BillingMonth { get; set; }
    public decimal Amount { get; set; }
    public DateTime DueDate { get; set; }
    public BillStatus Status { get; set; } = BillStatus.Pending;

    public User Customer{get;set;}=null!;
    public Meter Meter{get;set;}=null!;
    public ICollection<BillDay> BillDays{get;set;}=new List<BillDay>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

}