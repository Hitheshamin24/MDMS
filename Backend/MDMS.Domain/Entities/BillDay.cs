using MDMS.Domain.Common;

namespace MDMS.Domain.Entities;

public class BillDay : BaseEntity
{
    public Guid BillId { get; set; }

    public DateTime ReadingDate { get; set; }

    public decimal ReadingValue { get; set; }

    public decimal Consumption { get; set; }

    public decimal Cost { get; set; }

    // Navigation property
    public Bill Bill { get; set; } = null!;
}