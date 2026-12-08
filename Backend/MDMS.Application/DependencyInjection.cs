using MDMS.Application.Interfaces;
using MDMS.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace MDMS.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services)
    {
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IZoneService, ZoneService>();
        services.AddScoped<IMeterService, MeterService>();
        services.AddScoped<IMeterReadingService, MeterReadingService>();
        services.AddScoped<IBillService, BillService>();
        services.AddScoped<IAlertService, AlertService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IZoneSettingsService, ZoneSettingsService>();
        services.AddScoped<IEnterpriseSettingsService, EnterpriseSettingsService>();
        services.AddScoped<ICsvService, CsvService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IMapService, MapService>();
        services.AddScoped<IBulkMeterCommandService, BulkMeterCommandService>();
        services.AddScoped<IMeterCommandProcessor, MeterCommandProcessor>();
        services.AddScoped<IPaymentService, PaymentService>();
        return services;
    }
}