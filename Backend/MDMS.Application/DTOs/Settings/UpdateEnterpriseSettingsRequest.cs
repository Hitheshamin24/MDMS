using System.ComponentModel.DataAnnotations;

namespace MDMS.Application.DTOs.Settings;

public class UpdateEnterpriseSettingsRequest
{
    [Range(30, 3650)]
    public int DataRetentionPeriodDays { get; set; }

    [Range(5, 1440)]
    public int AutoLogoutMinutes { get; set; }

    [Range(30, 3650)]
    public int AuditRetentionPeriodDays { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string TimeZone { get; set; } = string.Empty;

    [Required]
    [StringLength(10, MinimumLength = 2)]
    public string DefaultLanguage { get; set; } = string.Empty;

    [Required]
    [StringLength(10, MinimumLength = 3)]
    public string Currency { get; set; } = string.Empty;

    public bool DefaultEmailNotificationsEnabled { get; set; }

    public bool DefaultSmsNotificationsEnabled { get; set; }
}
