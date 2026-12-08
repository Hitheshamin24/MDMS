using MDMS.API.Controllers;
using MDMS.Application.Common;
using MDMS.Application.DTOs.Alerts;
using MDMS.Application.Services;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Tests.Fakes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MDMS.Tests;

public class HighConsumptionAlertTests
{
    private static (AlertService Service, FakeAlertRepository AlertRepo, FakeZoneSettingsRepository ZoneSettingsRepo, FakeMeterRepository MeterRepo)
        CreateSut(decimal defaultThreshold = 300m)
    {
        var alertRepo = new FakeAlertRepository();
        var zoneSettingsRepo = new FakeZoneSettingsRepository();
        var meterRepo = new FakeMeterRepository();
        var service = new AlertService(
            alertRepo,
            zoneSettingsRepo,
            meterRepo,
            Options.Create(new AlertSettings { DefaultHighConsumptionThreshold = defaultThreshold }),
            new FakeAuditLogService(),
            NullLogger<AlertService>.Instance);

        return (service, alertRepo, zoneSettingsRepo, meterRepo);
    }

    [Fact]
    public async Task EvaluateHighConsumption_CreatesAlertWhenThresholdExceeded_AndPreventsDuplicates()
    {
        var (service, alertRepo, zoneSettingsRepo, meterRepo) = CreateSut(defaultThreshold: 300m);
        var zone = new Zone { Name = "North Zone", IsActive = true };
        var customer = new User { FullName = "Ravi Kumar", Role = UserRole.Customer, ZoneId = zone.Id };
        var meter = new Meter
        {
            MeterNumber = "MTR-HIGH-1",
            ZoneId = zone.Id,
            Zone = zone,
            CustomerId = customer.Id,
            Customer = customer,
            Status = MeterStatus.Active
        };
        meterRepo.Meters.Add(meter);
        zoneSettingsRepo.Settings.Add(new ZoneSettings { ZoneId = zone.Id, HighConsumptionThreshold = 200m });

        var periodStart = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var periodEnd = periodStart.AddMonths(1);

        // Below threshold -> no alert.
        var below = await service.EvaluateHighConsumptionAsync(meter, 150m, periodStart, periodEnd);
        Assert.Null(below);
        Assert.Empty(alertRepo.Alerts);

        // Exceeds zone threshold (200) at 420 -> Critical severity alert created with Meter, Customer, Zone.
        var created = await service.EvaluateHighConsumptionAsync(meter, 420m, periodStart, periodEnd);
        Assert.NotNull(created);
        Assert.Equal(AlertType.HighConsumption, created!.Type);
        Assert.Equal(AlertSeverity.Critical, created.Severity);
        Assert.Equal(zone.Id, created.ZoneId);
        Assert.Equal(meter.Id, created.MeterId);
        Assert.Equal(customer.Id, created.CustomerId);
        Assert.Single(alertRepo.Alerts);

        // Duplicate evaluation for the same period/open event -> suppressed.
        var duplicate = await service.EvaluateHighConsumptionAsync(meter, 450m, periodStart, periodEnd);
        Assert.Null(duplicate);
        Assert.Single(alertRepo.Alerts);
    }

    [Fact]
    public async Task AlertsController_GetAndEvaluate_EnforceRoleAndZoneRestrictions()
    {
        var (service, alertRepo, _, meterRepo) = CreateSut(defaultThreshold: 100m);
        var zone1 = Guid.NewGuid();
        var zone2 = Guid.NewGuid();
        var cust1 = Guid.NewGuid();
        var cust2 = Guid.NewGuid();

        var meter1 = new Meter { MeterNumber = "MTR-Z1", ZoneId = zone1, CustomerId = cust1, Status = MeterStatus.Active };
        var meter2 = new Meter { MeterNumber = "MTR-Z2", ZoneId = zone2, CustomerId = cust2, Status = MeterStatus.Active };
        meterRepo.Meters.AddRange([meter1, meter2]);

        alertRepo.Alerts.Add(new Alert { ZoneId = zone1, MeterId = meter1.Id, CustomerId = cust1, Type = AlertType.HighConsumption, Severity = AlertSeverity.High });
        alertRepo.Alerts.Add(new Alert { ZoneId = zone2, MeterId = meter2.Id, CustomerId = cust2, Type = AlertType.HighConsumption, Severity = AlertSeverity.Medium });

        var userService = new UserService(new FakeUserRepository(), new FakeZoneRepository(), new FakeAuthService(), new FakeAuditLogService());

        // ZoneAdmin 1 sees only Zone 1 alerts.
        var zone1Controller = new AlertsController(
            service,
            userService,
            new FakeCurrentUserService { UserId = Guid.NewGuid(), Role = UserRole.ZoneAdmin, ZoneId = zone1 });

        var zone1ListOk = Assert.IsType<OkObjectResult>(await zone1Controller.GetAll());
        var zone1Alerts = Assert.IsAssignableFrom<IEnumerable<AlertDto>>(zone1ListOk.Value).ToList();
        Assert.Single(zone1Alerts);
        Assert.Equal(zone1, zone1Alerts[0].ZoneId);

        // ZoneAdmin 1 cannot evaluate a meter in Zone 2.
        var crossZoneEval = await zone1Controller.EvaluateHighConsumption(new EvaluateHighConsumptionRequest
        {
            MeterId = meter2.Id,
            Consumption = 250m
        });
        var forbidObj = Assert.IsType<ObjectResult>(crossZoneEval);
        Assert.Equal(StatusCodes.Status403Forbidden, forbidObj.StatusCode);

        // Customer sees only their own alerts and cannot invoke EvaluateHighConsumption.
        var customerController = new AlertsController(
            service,
            userService,
            new FakeCurrentUserService { UserId = cust2, Role = UserRole.Customer, ZoneId = zone2 });

        var custListOk = Assert.IsType<OkObjectResult>(await customerController.GetAll());
        var custAlerts = Assert.IsAssignableFrom<IEnumerable<AlertDto>>(custListOk.Value).ToList();
        Assert.Single(custAlerts);
        Assert.Equal(cust2, custAlerts[0].CustomerId);

        var custEval = await customerController.EvaluateHighConsumption(new EvaluateHighConsumptionRequest
        {
            MeterId = meter2.Id,
            Consumption = 250m
        });
        var custForbid = Assert.IsType<ObjectResult>(custEval);
        Assert.Equal(StatusCodes.Status403Forbidden, custForbid.StatusCode);
    }

    [Fact]
    public async Task AlertService_UsesDefaultThresholdFallbackWhenZoneSettingsMissing()
    {
        var (service, alertRepo, _, meterRepo) = CreateSut(defaultThreshold: 250m);
        var zone = new Zone { Name = "Fallback Zone", IsActive = true };
        var customerId = Guid.NewGuid();
        var meter = new Meter
        {
            MeterNumber = "MTR-FALLBACK",
            ZoneId = zone.Id,
            Zone = zone,
            CustomerId = customerId,
            Status = MeterStatus.Active
        };
        meterRepo.Meters.Add(meter);

        var result = await service.EvaluateMeterConsumptionAsync(
            new EvaluateHighConsumptionRequest { MeterId = meter.Id, Consumption = 300m },
            Guid.NewGuid(),
            UserRole.EnterpriseAdmin,
            null);

        Assert.True(result.Succeeded);
        Assert.True(result.Data!.ThresholdExceeded);
        Assert.True(result.Data.AlertCreated);
        Assert.Equal(250m, result.Data.Threshold);
        var saved = Assert.Single(alertRepo.Alerts);
        Assert.Equal(AlertSeverity.Medium, saved.Severity);
        Assert.Equal(customerId, saved.CustomerId);
    }
}
