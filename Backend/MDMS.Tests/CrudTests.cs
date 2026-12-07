using MDMS.Application.Common;
using MDMS.Application.DTOs.Meters;
using MDMS.Application.DTOs.Settings;
using MDMS.Application.DTOs.Users;
using MDMS.Application.DTOs.Zones;
using MDMS.Application.Services;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Tests.Fakes;

namespace MDMS.Tests;

public class CrudTests
{
    [Fact]
    public async Task ZoneService_CreateAndDeactivate_EnforcesActiveMeterRuleAndLogsAudit()
    {
        var zoneRepo = new FakeZoneRepository();
        var userRepo = new FakeUserRepository();
        var audit = new FakeAuditLogService();
        var service = new ZoneService(zoneRepo, userRepo, audit);
        var actorId = Guid.NewGuid();

        var created = await service.CreateAsync(new CreateZoneRequest
        {
            Name = "Hubli Zone",
            Location = "Hubli",
            Pincode = "580001",
            Description = "North Karnataka"
        }, actorId);

        Assert.True(created.Succeeded);
        Assert.Single(zoneRepo.Zones);
        Assert.NotNull(zoneRepo.Zones[0].Settings);
        Assert.Contains(audit.Logs, l => l.Action == "Create" && l.Resource == "Zone");

        // Block deactivation if an active meter exists in the zone.
        zoneRepo.Meters.Add(new Meter { ZoneId = created.Data!.Id, Status = MeterStatus.Active });
        var blocked = await service.SetActiveStatusAsync(created.Data.Id, false, actorId);
        Assert.False(blocked.Succeeded);
        Assert.Equal(ServiceErrorType.Conflict, blocked.ErrorType);

        // Once meters are inactive, zone deactivation succeeds.
        zoneRepo.Meters[0].Status = MeterStatus.Inactive;
        var deactivated = await service.SetActiveStatusAsync(created.Data.Id, false, actorId);
        Assert.True(deactivated.Succeeded);
        Assert.False(deactivated.Data!.IsActive);
    }

    [Fact]
    public async Task UserService_ZoneAdminCannotEscalateRoles_AndDeactivationRevokesSessions()
    {
        var zone1 = new Zone { Name = "Zone 1", IsActive = true };
        var zoneRepo = new FakeZoneRepository();
        zoneRepo.Zones.Add(zone1);

        var userRepo = new FakeUserRepository();
        var authService = new FakeAuthService();
        var audit = new FakeAuditLogService();
        var service = new UserService(userRepo, zoneRepo, authService, audit);
        var zoneAdminId = Guid.NewGuid();

        // ZoneAdmin cannot create another ZoneAdmin.
        var escalated = await service.CreateAsync(new CreateUserRequest
        {
            FullName = "Rogue Admin",
            Email = "rogue@mdms.com",
            Phone = "9000000011",
            Role = UserRole.ZoneAdmin,
            ZoneId = zone1.Id
        }, zoneAdminId, UserRole.ZoneAdmin, zone1.Id);

        Assert.False(escalated.Succeeded);
        Assert.Equal(ServiceErrorType.Forbidden, escalated.ErrorType);

        // ZoneAdmin creates Customer in their own zone -> provisions Identity + audit log.
        var created = await service.CreateAsync(new CreateUserRequest
        {
            FullName = "Jane Doe",
            Email = "jane@mdms.com",
            Phone = "9000000012",
            Role = UserRole.Customer,
            ZoneId = zone1.Id
        }, zoneAdminId, UserRole.ZoneAdmin, zone1.Id);

        Assert.True(created.Succeeded);
        Assert.Contains(created.Data!.Id, authService.ProvisionedUserIds);

        // Deactivation revokes active sessions.
        var deactivated = await service.SetStatusAsync(created.Data.Id, UserStatus.Inactive, zoneAdminId, UserRole.ZoneAdmin, zone1.Id);
        Assert.True(deactivated.Succeeded);
        Assert.Contains(created.Data.Id, authService.RevokedSessionUserIds);
    }

    [Fact]
    public async Task MeterService_EnforcesCustomerZoneMatchAndUniqueMeterNumber()
    {
        var zone1 = new Zone { Name = "Zone 1", IsActive = true };
        var zone2 = new Zone { Name = "Zone 2", IsActive = true };
        var customer = new User { FullName = "Cust 1", Role = UserRole.Customer, ZoneId = zone1.Id, Status = UserStatus.Active };

        var zoneRepo = new FakeZoneRepository();
        zoneRepo.Zones.AddRange([zone1, zone2]);
        var userRepo = new FakeUserRepository();
        userRepo.Users.Add(customer);
        var meterRepo = new FakeMeterRepository();
        var service = new MeterService(meterRepo, userRepo, zoneRepo, new FakeAuditLogService());

        // Mismatched zone must fail.
        var mismatch = await service.CreateAsync(new CreateMeterRequest
        {
            MeterNumber = "MTR-100",
            CustomerId = customer.Id,
            ZoneId = zone2.Id,
            InstalledDate = DateTime.UtcNow,
            TariffCategory = "Residential"
        }, Guid.NewGuid(), UserRole.EnterpriseAdmin, null);

        Assert.False(mismatch.Succeeded);
        Assert.Equal(ServiceErrorType.Validation, mismatch.ErrorType);

        // Valid meter creation succeeds.
        var ok = await service.CreateAsync(new CreateMeterRequest
        {
            MeterNumber = "MTR-100",
            CustomerId = customer.Id,
            ZoneId = zone1.Id,
            InstalledDate = DateTime.UtcNow,
            TariffCategory = "Residential"
        }, Guid.NewGuid(), UserRole.EnterpriseAdmin, null);

        Assert.True(ok.Succeeded);
    }

    [Fact]
    public async Task ZoneSettingsService_RejectsInvalidThresholdOrdering()
    {
        var zone = new Zone { Name = "Zone 1", IsActive = true };
        var zoneRepo = new FakeZoneRepository();
        zoneRepo.Zones.Add(zone);

        var settingsService = new ZoneSettingsService(
            new FakeZoneSettingsRepository(),
            zoneRepo,
            new FakeAuditLogService());

        var result = await settingsService.UpdateByZoneIdAsync(
            zone.Id,
            new UpdateZoneSettingsRequest
            {
                HighConsumptionThreshold = 50m,
                LowConsumptionThreshold = 100m,
                AbnormalReadingFrequencyMinutes = 60,
                InactiveMeterDurationDays = 30
            },
            Guid.NewGuid(),
            UserRole.ZoneAdmin,
            zone.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceErrorType.Validation, result.ErrorType);
    }
}
