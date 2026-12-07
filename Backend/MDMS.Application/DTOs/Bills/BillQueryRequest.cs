using MDMS.Application.Common;
using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Bills;

public class BillQueryRequest : BaseQueryRequest
{
    public Guid? ZoneId { get; set; }

    public Guid? CustomerId { get; set; }

    public Guid? MeterId { get; set; }

    public BillStatus? Status { get; set; }

    public DateTime? BillingMonthFrom { get; set; }

    public DateTime? BillingMonthTo { get; set; }
}
