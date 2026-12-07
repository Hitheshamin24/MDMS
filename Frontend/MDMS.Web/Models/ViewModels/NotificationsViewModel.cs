using MDMS.Web.Models.DTOs;

namespace MDMS.Web.Models.ViewModels;

public class NotificationPreferenceViewModel
{
    public Guid UserId { get; set; }

    public bool EmailEnabled { get; set; } = true;

    public bool SmsEnabled { get; set; } = true;
}

public class NotificationsViewModel
{
    public List<NotificationDto> Notifications { get; set; } = new();

    public int UnreadCount { get; set; }

    public NotificationPreferenceViewModel Preferences { get; set; } = new();
}
