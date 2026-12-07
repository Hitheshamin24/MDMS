using System.ComponentModel.DataAnnotations;
using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Notifications;

public class NotificationPreferenceDto
{
    public Guid UserId { get; set; }

    public bool EmailEnabled { get; set; }

    public bool SmsEnabled { get; set; }
}

public class UpdateNotificationPreferenceRequest
{
    public bool EmailEnabled { get; set; }

    public bool SmsEnabled { get; set; }
}

public class SendNotificationRequest
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(1000, MinimumLength = 2)]
    public string Message { get; set; } = string.Empty;

    public NotificationType Type { get; set; } = NotificationType.System;
}
