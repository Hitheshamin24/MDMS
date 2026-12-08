using MDMS.Application.Common;
using MDMS.Application.Interfaces;
using MDMS.Infrastructure.Email;
using MDMS.Infrastructure.Identity;
using MDMS.Infrastructure.Messaging;
using MDMS.Infrastructure.Notifications;
using MDMS.Infrastructure.Persistence;
using MDMS.Infrastructure.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MDMS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
      this IServiceCollection services,
      IConfiguration configuration
  )
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection")
            ));
        services.AddDataProtection();

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;

                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireNonAlphanumeric = true;

                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<IdentityRole<Guid>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IZoneRepository, ZoneRepository>();
        services.AddScoped<IMeterRepository, MeterRepository>();
        services.AddScoped<IMeterReadingRepository, MeterReadingRepository>();
        services.AddScoped<IBillRepository, BillRepository>();
        services.AddScoped<IAlertRepository, AlertRepository>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<IAuditLogRepository, AuditLogRepository>();
        services.AddScoped<IZoneSettingsRepository, ZoneSettingsRepository>();
        services.AddScoped<IEnterpriseSettingsRepository, EnterpriseSettingsRepository>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IBulkMeterCommandRepository, BulkMeterCommandRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.Configure<RabbitMqSettings>(configuration.GetSection(RabbitMqSettings.SectionName));
        services.Configure<BillingSettings>(configuration.GetSection(BillingSettings.SectionName));
        services.Configure<AlertSettings>(configuration.GetSection(AlertSettings.SectionName));
        services.AddScoped<IMeterCommandPublisher, RabbitMqMeterCommandPublisher>();
        services.AddScoped<IMeterCommandSimulator, SimulatedMeterCommandExecutor>();
        services.Configure<EmailSettings>(configuration.GetSection(EmailSettings.SectionName));
        services.AddScoped<IEmailService, EmailService>();
        services.AddScoped<ISmsService, SimulatedSmsService>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IAuthService,AuthService>();
        return services;
    }

}