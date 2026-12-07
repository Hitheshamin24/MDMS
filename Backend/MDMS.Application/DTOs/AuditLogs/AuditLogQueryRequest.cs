using MDMS.Application.Common;

namespace MDMS.Application.DTOs.AuditLogs;

public class AuditLogQueryRequest : BaseQueryRequest
{
    public Guid? ZoneId { get; set; }

    public Guid? UserId { get; set; }

    public string? Action { get; set; }

    public string? Resource { get; set; }

    public string? Status { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }
}
