namespace MDMS.Web.Models.DTOs;

public class NotificationDto
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;

    public int Type { get; set; }

    public bool IsRead { get; set; }
}