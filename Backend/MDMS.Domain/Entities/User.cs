using MDMS.Domain.Common;
using MDMS.Domain.Enums;

namespace MDMS.Domain.Entities;

public class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public Guid? ZoneId { get; set; }
    public UserStatus Status { get; set; } = UserStatus.Active;
    public Zone? Zone { get; set; }
    public UserNotificationPreference? NotificationPreference { get; set; }
    public ICollection<Meter> Meters { get; set; } = new List<Meter>();
    public ICollection<Alert> Alerts { get; set; } = new List<Alert>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    public ICollection<Bill> Bills { get; set; } = new List<Bill>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
    
}