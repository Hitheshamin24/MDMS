using MDMS.Domain.Common;

namespace MDMS.Domain.Entities;

public class UserNotificationPreference : BaseEntity
{
    public Guid UserId { get; set; }

    public bool EmailEnabled { get; set; } = true;

    public bool SmsEnabled { get; set; } = true;

    // Navigation property
    public User User { get; set; } = null!;
}