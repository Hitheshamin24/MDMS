using MDMS.Application.Common;
using MDMS.Application.DTOs.Alerts;
using MDMS.Application.DTOs.AuditLogs;
using MDMS.Application.DTOs.Auth;
using MDMS.Application.DTOs.Meters;
using MDMS.Application.DTOs.Reports;
using MDMS.Application.DTOs.Users;
using MDMS.Application.DTOs.Zones;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Tests.Fakes;

public sealed class FakeCurrentUserService : ICurrentUserService
{
    public Guid? UserId { get; set; }
    public string? Email { get; set; }
    public UserRole? Role { get; set; }
    public Guid? ZoneId { get; set; }
    public bool IsAuthenticated { get; set; } = true;
    public bool IsEnterpriseAdmin => Role == UserRole.EnterpriseAdmin;
    public bool IsZoneAdmin => Role == UserRole.ZoneAdmin;
    public bool IsCustomer => Role == UserRole.Customer;
}

public sealed class FakeAuditLogService : IAuditLogService
{
    public List<AuditLogDto> Logs { get; } = new();

    public Task<AuditLogDto?> GetByIdAsync(Guid id) =>
        Task.FromResult(Logs.FirstOrDefault(l => l.Id == id));

    public Task<IEnumerable<AuditLogDto>> GetAllAsync() =>
        Task.FromResult<IEnumerable<AuditLogDto>>(Logs);

    public Task<PagedResult<AuditLogDto>> GetPagedAsync(AuditLogQueryRequest query) =>
        Task.FromResult(PagedResult<AuditLogDto>.Create(Logs, Logs.Count, 1, 20));

    public Task<IEnumerable<AuditLogDto>> GetByUserIdAsync(Guid userId) =>
        Task.FromResult<IEnumerable<AuditLogDto>>(Logs.Where(l => l.UserId == userId));

    public Task<IEnumerable<AuditLogDto>> GetByZoneIdAsync(Guid zoneId) =>
        Task.FromResult<IEnumerable<AuditLogDto>>(Logs);

    public Task<IEnumerable<AuditLogDto>> GetByDateRangeAsync(DateTime startDate, DateTime endDate) =>
        Task.FromResult<IEnumerable<AuditLogDto>>(Logs);

    public Task<IEnumerable<AuditLogDto>> GetByZoneIdAndDateRangeAsync(Guid zoneId, DateTime startDate, DateTime endDate) =>
        Task.FromResult<IEnumerable<AuditLogDto>>(Logs);

    public Task LogAsync(Guid? userId, string action, string resource, string status = "Success")
    {
        Logs.Add(new AuditLogDto
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Action = action,
            Resource = resource,
            Status = status,
            CreatedAt = DateTime.UtcNow
        });
        return Task.CompletedTask;
    }
}

public sealed class FakeEmailService : IEmailService
{
    public List<(string To, string Subject, string Body)> SentEmails { get; } = new();

    public Task SendEmailAsync(string toEmail, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        SentEmails.Add((toEmail, subject, htmlBody));
        return Task.CompletedTask;
    }
}

public sealed class FakeSmsService : ISmsService
{
    public List<(string Phone, string Message)> SentSms { get; } = new();

    public Task SendSmsAsync(string phoneNumber, string message, CancellationToken cancellationToken = default)
    {
        SentSms.Add((phoneNumber, message));
        return Task.CompletedTask;
    }
}

public sealed class FakeAuthService : IAuthService
{
    public List<Guid> ProvisionedUserIds { get; } = new();
    public List<Guid> RevokedSessionUserIds { get; } = new();
    public bool FailNextProvision { get; set; }

    public Func<LoginRequest, string?, AuthSessionResult?>? OnLogin { get; set; }
    public Func<string, string?, AuthSessionResult?>? OnRefresh { get; set; }
    public List<string> LoggedOutTokens { get; } = new();
    public bool SetPasswordResult { get; set; } = true;
    public bool ResetPasswordResult { get; set; } = true;

    public Task<AuthSessionResult?> LoginAsync(LoginRequest request, string? ipAddress = null) =>
        Task.FromResult(OnLogin?.Invoke(request, ipAddress));

    public Task<AuthSessionResult?> RefreshTokenAsync(string refreshToken, string? ipAddress = null) =>
        Task.FromResult(OnRefresh?.Invoke(refreshToken, ipAddress));

    public Task LogoutAsync(string refreshToken)
    {
        LoggedOutTokens.Add(refreshToken);
        return Task.CompletedTask;
    }

    public Task<string?> GeneratePasswordSetupTokenAsync(Guid userId) =>
        Task.FromResult<string?>("setup-token");

    public Task RequestPasswordSetupAsync(string email) => Task.CompletedTask;

    public Task<bool> SendPasswordSetupEmailAsync(Guid userId) => Task.FromResult(true);

    public Task<bool> SetPasswordAsync(SetPasswordRequest request) => Task.FromResult(SetPasswordResult);

    public Task ForgotPasswordAsync(string email) => Task.CompletedTask;

    public Task<bool> ResetPasswordAsync(ResetPasswordRequest request) => Task.FromResult(ResetPasswordResult);

    public Task<ServiceResult> ProvisionAccountAsync(User domainUser, bool sendPasswordSetupEmail = true)
    {
        if (FailNextProvision)
            return Task.FromResult(ServiceResult.Failure("Provision failed.", ServiceErrorType.Validation));

        ProvisionedUserIds.Add(domainUser.Id);
        return Task.FromResult(ServiceResult.Success());
    }

    public Task<ServiceResult> SyncAccountAsync(User domainUser) =>
        Task.FromResult(ServiceResult.Success());

    public Task RevokeUserSessionsAsync(Guid domainUserId)
    {
        RevokedSessionUserIds.Add(domainUserId);
        return Task.CompletedTask;
    }
}

public sealed class FakeZoneRepository : IZoneRepository
{
    public List<Zone> Zones { get; } = new();
    public List<Meter> Meters { get; } = new();

    public Task<Zone?> GetByIdAsync(Guid id) =>
        Task.FromResult(Zones.FirstOrDefault(z => z.Id == id));

    public Task<IEnumerable<Zone>> GetAllAsync() =>
        Task.FromResult<IEnumerable<Zone>>(Zones);

    public Task<PagedResult<Zone>> GetPagedAsync(ZoneQueryRequest query, Guid? scopedZoneId = null)
    {
        var items = Zones.Where(z => !scopedZoneId.HasValue || z.Id == scopedZoneId.Value).ToList();
        return Task.FromResult(PagedResult<Zone>.Create(items, items.Count, 1, 20));
    }

    public Task<Zone?> GetByAdminIdAsync(Guid adminId) =>
        Task.FromResult(Zones.FirstOrDefault(z => z.AssignedAdminId == adminId));

    public Task<bool> ExistsByNameAsync(string name, Guid? excludeZoneId = null) =>
        Task.FromResult(Zones.Any(z =>
            string.Equals(z.Name, name.Trim(), StringComparison.OrdinalIgnoreCase) &&
            (!excludeZoneId.HasValue || z.Id != excludeZoneId.Value)));

    public Task<bool> HasActiveMetersAsync(Guid zoneId) =>
        Task.FromResult(Meters.Any(m => m.ZoneId == zoneId && m.Status == MeterStatus.Active));

    public Task AddAsync(Zone zone)
    {
        Zones.Add(zone);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Zone zone) => Task.CompletedTask;
}

public sealed class FakeUserRepository : IUserRepository
{
    public List<User> Users { get; } = new();

    public Task<User?> GetByIdAsync(Guid id) =>
        Task.FromResult(Users.FirstOrDefault(u => u.Id == id));

    public Task<IEnumerable<User>> GetAllAsync() =>
        Task.FromResult<IEnumerable<User>>(Users);

    public Task<PagedResult<User>> GetPagedAsync(UserQueryRequest query)
    {
        var q = Users.AsEnumerable();
        if (query.ZoneId.HasValue) q = q.Where(u => u.ZoneId == query.ZoneId.Value);
        if (query.Role.HasValue) q = q.Where(u => u.Role == query.Role.Value);
        var list = q.ToList();
        return Task.FromResult(PagedResult<User>.Create(list, list.Count, 1, 20));
    }

    public Task<IEnumerable<User>> GetByZoneIdAsync(Guid zoneId) =>
        Task.FromResult<IEnumerable<User>>(Users.Where(u => u.ZoneId == zoneId));

    public Task<IEnumerable<User>> GetCustomersAsync() =>
        Task.FromResult<IEnumerable<User>>(Users.Where(u => u.Role == UserRole.Customer));

    public Task<IEnumerable<User>> GetCustomersByZoneIdAsync(Guid zoneId) =>
        Task.FromResult<IEnumerable<User>>(Users.Where(u => u.Role == UserRole.Customer && u.ZoneId == zoneId));

    public Task<bool> ExistsByEmailAsync(string email, Guid? excludeUserId = null) =>
        Task.FromResult(Users.Any(u =>
            string.Equals(u.Email, email.Trim(), StringComparison.OrdinalIgnoreCase) &&
            (!excludeUserId.HasValue || u.Id != excludeUserId.Value)));

    public Task AddAsync(User user)
    {
        Users.Add(user);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(User user) => Task.CompletedTask;

    public Task DeleteAsync(User user)
    {
        Users.Remove(user);
        return Task.CompletedTask;
    }
}

public sealed class FakeMeterRepository : IMeterRepository
{
    public List<Meter> Meters { get; } = new();

    public Task<Meter?> GetByIdAsync(Guid id) =>
        Task.FromResult(Meters.FirstOrDefault(m => m.Id == id));

    public Task<IEnumerable<Meter>> GetAllAsync() =>
        Task.FromResult<IEnumerable<Meter>>(Meters);

    public Task<PagedResult<Meter>> GetPagedAsync(MeterQueryRequest query)
    {
        var list = Meters.ToList();
        return Task.FromResult(PagedResult<Meter>.Create(list, list.Count, 1, 20));
    }

    public Task<IEnumerable<Meter>> GetByCustomerIdAsync(Guid customerId) =>
        Task.FromResult<IEnumerable<Meter>>(Meters.Where(m => m.CustomerId == customerId));

    public Task<IEnumerable<Meter>> GetByZoneIdAsync(Guid zoneId) =>
        Task.FromResult<IEnumerable<Meter>>(Meters.Where(m => m.ZoneId == zoneId));

    public Task<bool> ExistsByMeterNumberAsync(string meterNumber, Guid? excludeMeterId = null) =>
        Task.FromResult(Meters.Any(m =>
            string.Equals(m.MeterNumber, meterNumber.Trim(), StringComparison.OrdinalIgnoreCase) &&
            (!excludeMeterId.HasValue || m.Id != excludeMeterId.Value)));

    public Task AddAsync(Meter meter)
    {
        Meters.Add(meter);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Meter meter) => Task.CompletedTask;
}

public sealed class FakeZoneSettingsRepository : IZoneSettingsRepository
{
    public List<ZoneSettings> Settings { get; } = new();

    public Task<ZoneSettings?> GetByZoneIdAsync(Guid zoneId) =>
        Task.FromResult(Settings.FirstOrDefault(s => s.ZoneId == zoneId));

    public Task<ZoneSettings?> GetTrackedByZoneIdAsync(Guid zoneId) =>
        GetByZoneIdAsync(zoneId);

    public Task<IEnumerable<ZoneSettings>> GetAllAsync() =>
        Task.FromResult<IEnumerable<ZoneSettings>>(Settings);

    public Task AddAsync(ZoneSettings settings)
    {
        Settings.Add(settings);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(ZoneSettings settings) => Task.CompletedTask;
}

public sealed class FakeEnterpriseSettingsRepository : IEnterpriseSettingsRepository
{
    public EnterpriseSettings? Current { get; set; }

    public Task<EnterpriseSettings?> GetAsync() => Task.FromResult(Current);

    public Task<EnterpriseSettings?> GetTrackedAsync() => Task.FromResult(Current);

    public Task AddAsync(EnterpriseSettings settings)
    {
        Current = settings;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(EnterpriseSettings settings) => Task.CompletedTask;
}

public sealed class FakeNotificationRepository : INotificationRepository
{
    public List<Notification> Notifications { get; } = new();
    public Dictionary<Guid, UserNotificationPreference> Preferences { get; } = new();

    public Task<Notification?> GetByIdAsync(Guid id) =>
        Task.FromResult(Notifications.FirstOrDefault(n => n.Id == id));

    public Task<IEnumerable<Notification>> GetAllAsync() =>
        Task.FromResult<IEnumerable<Notification>>(Notifications);

    public Task<IEnumerable<Notification>> GetByUserIdAsync(Guid userId) =>
        Task.FromResult<IEnumerable<Notification>>(Notifications.Where(n => n.UserId == userId));

    public Task<IEnumerable<Notification>> GetUnreadByUserIdAsync(Guid userId) =>
        Task.FromResult<IEnumerable<Notification>>(Notifications.Where(n => n.UserId == userId && !n.IsRead));

    public Task<int> GetUnreadCountByUserIdAsync(Guid userId) =>
        Task.FromResult(Notifications.Count(n => n.UserId == userId && !n.IsRead));

    public Task AddAsync(Notification notification)
    {
        Notifications.Add(notification);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Notification notification) => Task.CompletedTask;

    public Task<int> MarkAllAsReadAsync(Guid userId)
    {
        var unread = Notifications.Where(n => n.UserId == userId && !n.IsRead).ToList();
        foreach (var n in unread)
            n.IsRead = true;
        return Task.FromResult(unread.Count);
    }

    public Task<UserNotificationPreference?> GetPreferenceByUserIdAsync(Guid userId) =>
        Task.FromResult(Preferences.TryGetValue(userId, out var pref) ? pref : null);

    public Task<UserNotificationPreference> UpsertPreferenceAsync(Guid userId, bool emailEnabled, bool smsEnabled)
    {
        var pref = new UserNotificationPreference
        {
            UserId = userId,
            EmailEnabled = emailEnabled,
            SmsEnabled = smsEnabled
        };
        Preferences[userId] = pref;
        return Task.FromResult(pref);
    }
}

public sealed class FakeAlertRepository : IAlertRepository
{
    public List<Alert> Alerts { get; } = new();

    public Task<Alert?> GetByIdAsync(Guid id) =>
        Task.FromResult(Alerts.FirstOrDefault(a => a.Id == id));

    public Task<IEnumerable<Alert>> GetAllAsync() =>
        Task.FromResult<IEnumerable<Alert>>(Alerts);

    public Task<PagedResult<Alert>> GetPagedAsync(AlertQueryRequest query) =>
        Task.FromResult(PagedResult<Alert>.Create(Alerts, Alerts.Count, 1, 20));

    public Task<IEnumerable<Alert>> GetByZoneIdAsync(Guid zoneId) =>
        Task.FromResult<IEnumerable<Alert>>(Alerts.Where(a => a.ZoneId == zoneId));

    public Task<IEnumerable<Alert>> GetByCustomerIdAsync(Guid customerId) =>
        Task.FromResult<IEnumerable<Alert>>(Alerts.Where(a => a.CustomerId == customerId));

    public Task<IEnumerable<Alert>> GetByStatusAsync(AlertStatus status) =>
        Task.FromResult<IEnumerable<Alert>>(Alerts.Where(a => a.Status == status));

    public Task<IEnumerable<Alert>> GetBySeverityAsync(AlertSeverity severity) =>
        Task.FromResult<IEnumerable<Alert>>(Alerts.Where(a => a.Severity == severity));

    public Task<bool> ExistsHighConsumptionAlertAsync(Guid meterId, DateTime periodStartUtc, DateTime periodEndUtc) =>
        Task.FromResult(Alerts.Any(a =>
            a.MeterId == meterId &&
            a.Type == AlertType.HighConsumption &&
            (a.Status != AlertStatus.Resolved || (a.CreatedAt >= periodStartUtc && a.CreatedAt < periodEndUtc))));

    public Task AddAsync(Alert alert)
    {
        Alerts.Add(alert);
        return Task.CompletedTask;
    }
}

public sealed class FakeReportRepository : IReportRepository
{
    public List<DailyConsumptionAggregate> DailyData { get; set; } = new();
    public int ActiveMeters { get; set; } = 3;
    public EnterpriseComparisonReportDto EnterpriseReport { get; set; } = new();
    public AuditReportSummaryDto AuditSummary { get; set; } = new();
    public Bill? BillForPdf { get; set; }

    public Task<List<DailyConsumptionAggregate>> GetZoneDailyConsumptionAsync(Guid zoneId, DateTime? startDate, DateTime? endDate) =>
        Task.FromResult(DailyData);

    public Task<int> GetActiveMeterCountByZoneAsync(Guid zoneId) =>
        Task.FromResult(ActiveMeters);

    public Task<List<DailyConsumptionAggregate>> GetMeterDailyConsumptionAsync(Guid meterId, DateTime? startDate, DateTime? endDate) =>
        Task.FromResult(DailyData);

    public Task<(decimal? LatestValue, DateTime? LatestTimestamp, decimal TotalBilledAmount)> GetMeterSummaryAsync(Guid meterId) =>
        Task.FromResult<(decimal?, DateTime?, decimal)>((1420m, DateTime.UtcNow, 1500m));

    public Task<EnterpriseComparisonReportDto> GetEnterpriseComparisonAsync(DateTime? startDate, DateTime? endDate) =>
        Task.FromResult(EnterpriseReport);

    public Task<AuditReportSummaryDto> GetAuditSummaryAsync(Guid? zoneId, DateTime? startDate, DateTime? endDate) =>
        Task.FromResult(AuditSummary);

    public Task<Bill?> GetBillWithDetailsAsync(Guid billId) =>
        Task.FromResult(BillForPdf?.Id == billId ? BillForPdf : null);
}
