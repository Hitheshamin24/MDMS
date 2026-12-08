using MDMS.Domain.Common;

namespace MDMS.Domain.Entities;

public class EnterpriseSettings : BaseEntity
{
    public int DataRetentionPeriodDays { get; set; }

    public int AutoLogoutMinutes { get; set; }

    public int AuditRetentionPeriodDays { get; set; }

    public string TimeZone { get; set; } = "Asia/Kolkata";

    public string DefaultLanguage { get; set; } = "en";

    public string Currency { get; set; } = "INR";

    public bool DefaultEmailNotificationsEnabled { get; set; } = true;

    public bool DefaultSmsNotificationsEnabled { get; set; } = true;
}