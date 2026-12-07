using System.ComponentModel.DataAnnotations;

namespace MDMS.Application.DTOs.Settings;

public class UpdateZoneSettingsRequest
{
    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal HighConsumptionThreshold { get; set; }

    [Range(typeof(decimal), "0", "1000000")]
    public decimal LowConsumptionThreshold { get; set; }

    [Range(1, 10080)]
    public int AbnormalReadingFrequencyMinutes { get; set; }

    [Range(1, 3650)]
    public int InactiveMeterDurationDays { get; set; }

    public bool EmailNotificationsEnabled { get; set; }

    public bool SmsNotificationsEnabled { get; set; }
}
