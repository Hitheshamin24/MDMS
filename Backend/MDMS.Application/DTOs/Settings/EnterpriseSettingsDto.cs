namespace MDMS.Application.DTOs.Settings;

public class EnterpriseSettingsDto
{
    public Guid Id { get; set; }

    public int DataRetentionPeriodDays { get; set; }

    public int AutoLogoutMinutes { get; set; }

    public int AuditRetentionPeriodDays { get; set; }

    public string TimeZone { get; set; } = string.Empty;

    public string DefaultLanguage { get; set; } = string.Empty;

    public string Currency { get; set; } = string.Empty;

    public bool DefaultEmailNotificationsEnabled { get; set; }

    public bool DefaultSmsNotificationsEnabled { get; set; }
}