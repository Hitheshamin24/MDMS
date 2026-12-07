using System.Net;
using MDMS.Application.Common;
using MDMS.Application.DTOs.Notifications;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Application.Services;

public class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IUserRepository _userRepository;
    private readonly IEmailService _emailService;
    private readonly ISmsService _smsService;
    private readonly IAuditLogService _auditLogService;

    public NotificationService(
        INotificationRepository notificationRepository,
        IUserRepository userRepository,
        IEmailService emailService,
        ISmsService smsService,
        IAuditLogService auditLogService)
    {
        _notificationRepository = notificationRepository;
        _userRepository = userRepository;
        _emailService = emailService;
        _smsService = smsService;
        _auditLogService = auditLogService;
    }

    public async Task<NotificationDto?> GetByIdAsync(Guid id)
    {
        var notification = await _notificationRepository.GetByIdAsync(id);

        return notification is null ? null : MapToDto(notification);
    }

    public async Task<IEnumerable<NotificationDto>> GetAllAsync()
    {
        var notifications = await _notificationRepository.GetAllAsync();

        return notifications.Select(MapToDto);
    }

    public async Task<IEnumerable<NotificationDto>> GetByUserIdAsync(Guid userId)
    {
        var notifications =
            await _notificationRepository.GetByUserIdAsync(userId);

        return notifications.Select(MapToDto);
    }

    public async Task<IEnumerable<NotificationDto>> GetUnreadByUserIdAsync(
        Guid userId)
    {
        var notifications =
            await _notificationRepository.GetUnreadByUserIdAsync(userId);

        return notifications.Select(MapToDto);
    }

    public Task<int> GetUnreadCountAsync(Guid userId) =>
        _notificationRepository.GetUnreadCountByUserIdAsync(userId);

    public async Task<ServiceResult<NotificationDto>> MarkAsReadAsync(
        Guid id,
        Guid? actorUserId,
        UserRole actorRole)
    {
        var notification = await _notificationRepository.GetByIdAsync(id);
        if (notification is null)
        {
            return ServiceResult<NotificationDto>.Failure(
                "Notification not found.",
                ServiceErrorType.NotFound);
        }

        if (actorRole != UserRole.EnterpriseAdmin && actorUserId != notification.UserId)
        {
            return ServiceResult<NotificationDto>.Failure(
                "You can only mark your own notifications as read.",
                ServiceErrorType.Forbidden);
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            await _notificationRepository.UpdateAsync(notification);
        }

        return ServiceResult<NotificationDto>.Success(MapToDto(notification));
    }

    public Task<int> MarkAllAsReadAsync(Guid userId) =>
        _notificationRepository.MarkAllAsReadAsync(userId);

    public async Task<NotificationPreferenceDto> GetPreferencesAsync(Guid userId)
    {
        var pref = await _notificationRepository.GetPreferenceByUserIdAsync(userId);
        return new NotificationPreferenceDto
        {
            UserId = userId,
            EmailEnabled = pref?.EmailEnabled ?? true,
            SmsEnabled = pref?.SmsEnabled ?? true
        };
    }

    public async Task<NotificationPreferenceDto> UpdatePreferencesAsync(
        Guid userId,
        UpdateNotificationPreferenceRequest request)
    {
        var saved = await _notificationRepository.UpsertPreferenceAsync(
            userId,
            request.EmailEnabled,
            request.SmsEnabled);

        return new NotificationPreferenceDto
        {
            UserId = saved.UserId,
            EmailEnabled = saved.EmailEnabled,
            SmsEnabled = saved.SmsEnabled
        };
    }

    public async Task<ServiceResult<NotificationDto>> CreateAndDispatchAsync(
        SendNotificationRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole == UserRole.Customer)
        {
            return ServiceResult<NotificationDto>.Failure(
                "Customers cannot send notifications.",
                ServiceErrorType.Forbidden);
        }

        var targetUser = await _userRepository.GetByIdAsync(request.UserId);
        if (targetUser is null)
        {
            return ServiceResult<NotificationDto>.Failure(
                "Recipient user was not found.",
                ServiceErrorType.NotFound);
        }

        if (actorRole == UserRole.ZoneAdmin &&
            (!actorZoneId.HasValue || targetUser.ZoneId != actorZoneId.Value))
        {
            return ServiceResult<NotificationDto>.Failure(
                "ZoneAdmins can only send notifications to users within their assigned zone.",
                ServiceErrorType.Forbidden);
        }

        var notification = new Notification
        {
            UserId = targetUser.Id,
            Title = request.Title.Trim(),
            Message = request.Message.Trim(),
            Type = request.Type,
            IsRead = false
        };

        await _notificationRepository.AddAsync(notification);

        var pref = await _notificationRepository.GetPreferenceByUserIdAsync(targetUser.Id);
        if (pref?.EmailEnabled ?? true)
        {
            var safeTitle = WebUtility.HtmlEncode(notification.Title);
            var safeMessage = WebUtility.HtmlEncode(notification.Message);
            await _emailService.SendEmailAsync(
                targetUser.Email,
                $"MDMS — {notification.Title}",
                $"<h4>{safeTitle}</h4><p>{safeMessage}</p>");
        }

        if ((pref?.SmsEnabled ?? true) && !string.IsNullOrWhiteSpace(targetUser.Phone))
        {
            await _smsService.SendSmsAsync(
                targetUser.Phone,
                $"{notification.Title}: {notification.Message}");
        }

        await _auditLogService.LogAsync(actorUserId, "Create", "Notification", "Success");

        return ServiceResult<NotificationDto>.Success(MapToDto(notification));
    }

    private static NotificationDto MapToDto(Notification notification)
    {
        return new NotificationDto
        {
            Id = notification.Id,
            UserId = notification.UserId,
            Title = notification.Title,
            Message = notification.Message,
            Type = notification.Type,
            IsRead = notification.IsRead
        };
    }
}