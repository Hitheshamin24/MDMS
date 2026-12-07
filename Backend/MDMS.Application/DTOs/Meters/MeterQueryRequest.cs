using MDMS.Application.Common;
using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Meters;

public class MeterQueryRequest : BaseQueryRequest
{
    public Guid? ZoneId { get; set; }

    public Guid? CustomerId { get; set; }

    public MeterStatus? Status { get; set; }

    public string? TariffCategory { get; set; }
}
