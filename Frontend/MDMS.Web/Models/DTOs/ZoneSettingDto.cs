namespace MDMS.Web.Models.DTOs;

public class ZoneSettingDto
{
    public Guid Id { get; set; }

    public Guid ZoneId { get; set; }

    public string ZoneName { get; set; } = string.Empty;

    public decimal HighConsumptionThreshold { get; set; }

    public decimal LowConsumptionThreshold { get; set; }

    public int AbnormalReadingFrequencyMinutes { get; set; }

    public int InactiveMeterDurationDays { get; set; }

    public bool EmailNotificationsEnabled { get; set; }

    public bool SmsNotificationsEnabled { get; set; }
}