using MDMS.Domain.Common;

namespace MDMS.Domain.Entities;

public class AuditLog : BaseEntity
{
    public Guid? UserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string Resource { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    // Navigation property
    public User? User { get; set; }
}