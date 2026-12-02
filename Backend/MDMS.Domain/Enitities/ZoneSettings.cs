using MDMS.Domain.Common;

namespace MDMS.Domain.Entities;

public class ZoneSettings : BaseEntity
{
    public Guid ZoneId { get; set; }

    public decimal HighConsumptionThreshold { get; set; }

    public decimal LowConsumptionThreshold { get; set; }

    public int AbnormalReadingFrequencyMinutes { get; set; }

    public int InactiveMeterDurationDays { get; set; }

    public bool EmailNotificationsEnabled { get; set; } = true;

    public bool SmsNotificationsEnabled { get; set; } = true;

    // Navigation property
    public Zone Zone { get; set; } = null!;
}