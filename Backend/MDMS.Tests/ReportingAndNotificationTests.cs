using System.Text;
using MDMS.Application.Common;
using MDMS.Application.DTOs.Notifications;
using MDMS.Application.DTOs.Reports;
using MDMS.Application.Interfaces;
using MDMS.Application.Services;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Tests.Fakes;

namespace MDMS.Tests;

public class ReportingAndNotificationTests
{
    [Fact]
    public async Task ReportService_AggregatesDayWeekMonthYear_AndGeneratesValidPdf()
    {
        var zone = new Zone { Name = "Mangalore Zone", IsActive = true };
        var customer = new User { FullName = "Customer 1", Email = "c1@mdms.com", Role = UserRole.Customer, ZoneId = zone.Id };
        var meter = new Meter { MeterNumber = "MTR-001", CustomerId = customer.Id, Customer = customer, ZoneId = zone.Id, Zone = zone, TariffCategory = "Residential" };

        var bill = new Bill
        {
            CustomerId = customer.Id,
            Customer = customer,
            MeterId = meter.Id,
            Meter = meter,
            BillingMonth = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            DueDate = new DateTime(2026, 2, 15, 0, 0, 0, DateTimeKind.Utc),
            Amount = 650m,
            Status = BillStatus.Pending,
            BillDays =
            [
                new BillDay { ReadingDate = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), ReadingValue = 1010m, Consumption = 10m, Cost = 65m },
                new BillDay { ReadingDate = new DateTime(2026, 1, 8, 0, 0, 0, DateTimeKind.Utc), ReadingValue = 1025m, Consumption = 15m, Cost = 97.5m }
            ]
        };

        var reportRepo = new FakeReportRepository
        {
            DailyData =
            [
                new DailyConsumptionAggregate(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc), 10m, 65m, 1),
                new DailyConsumptionAggregate(new DateTime(2026, 1, 8, 0, 0, 0, DateTimeKind.Utc), 15m, 97.5m, 1)
            ],
            BillForPdf = bill
        };

        var zoneRepo = new FakeZoneRepository();
        zoneRepo.Zones.Add(zone);
        var meterRepo = new FakeMeterRepository();
        meterRepo.Meters.Add(meter);
        var settingsRepo = new FakeEnterpriseSettingsRepository { Current = new EnterpriseSettings { Currency = "INR" } };
        var audit = new FakeAuditLogService();

        var reportService = new ReportService(reportRepo, zoneRepo, meterRepo, settingsRepo, audit);

        var dayReport = await reportService.GetZoneConsumptionReportAsync(zone.Id, ReportGranularity.Day, null, null, UserRole.EnterpriseAdmin, null);
        var weekReport = await reportService.GetZoneConsumptionReportAsync(zone.Id, ReportGranularity.Week, null, null, UserRole.EnterpriseAdmin, null);
        var monthReport = await reportService.GetZoneConsumptionReportAsync(zone.Id, ReportGranularity.Month, null, null, UserRole.EnterpriseAdmin, null);
        var yearReport = await reportService.GetZoneConsumptionReportAsync(zone.Id, ReportGranularity.Year, null, null, UserRole.EnterpriseAdmin, null);

        Assert.Equal(2, dayReport.Data!.Series.Count);
        Assert.Equal(2, weekReport.Data!.Series.Count);
        Assert.Single(monthReport.Data!.Series);
        Assert.Single(yearReport.Data!.Series);
        Assert.Equal(25m, monthReport.Data.TotalConsumption);

        // Customer cannot download another customer's bill PDF.
        var deniedPdf = await reportService.GenerateBillPdfAsync(bill.Id, Guid.NewGuid(), UserRole.Customer, zone.Id);
        Assert.False(deniedPdf.Succeeded);
        Assert.Equal(ServiceErrorType.Forbidden, deniedPdf.ErrorType);

        // Owning customer can download valid PDF 1.4 bytes.
        var pdfResult = await reportService.GenerateBillPdfAsync(bill.Id, customer.Id, UserRole.Customer, zone.Id);
        Assert.True(pdfResult.Succeeded);
        var pdfText = Encoding.ASCII.GetString(pdfResult.Data.PdfBytes);
        Assert.StartsWith("%PDF-1.4", pdfText);
        Assert.Contains("%%EOF", pdfText);
        Assert.Contains("MTR-001", pdfText);
    }

    [Fact]
    public async Task NotificationService_RespectsPreferencesAndTracksUnreadAndReadAll()
    {
        var zoneId = Guid.NewGuid();
        var user = new User
        {
            FullName = "Customer",
            Email = "cust@mdms.com",
            Phone = "9111111111",
            Role = UserRole.Customer,
            ZoneId = zoneId
        };

        var userRepo = new FakeUserRepository();
        userRepo.Users.Add(user);
        var notifRepo = new FakeNotificationRepository();
        var email = new FakeEmailService();
        var sms = new FakeSmsService();
        var service = new NotificationService(notifRepo, userRepo, email, sms, new FakeAuditLogService());

        // Disable email, keep SMS enabled.
        await service.UpdatePreferencesAsync(user.Id, new UpdateNotificationPreferenceRequest
        {
            EmailEnabled = false,
            SmsEnabled = true
        });

        var sent = await service.CreateAndDispatchAsync(
            new SendNotificationRequest
            {
                UserId = user.Id,
                Title = "High Usage",
                Message = "Usage exceeded threshold.",
                Type = NotificationType.Alert
            },
            Guid.NewGuid(),
            UserRole.ZoneAdmin,
            zoneId);

        Assert.True(sent.Succeeded);
        Assert.Empty(email.SentEmails);
        Assert.Single(sms.SentSms);
        Assert.Equal(1, await service.GetUnreadCountAsync(user.Id));

        // Mark all as read clears unread count.
        var marked = await service.MarkAllAsReadAsync(user.Id);
        Assert.Equal(1, marked);
        Assert.Equal(0, await service.GetUnreadCountAsync(user.Id));
    }
}
