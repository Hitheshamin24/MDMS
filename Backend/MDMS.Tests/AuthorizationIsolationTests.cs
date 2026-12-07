using MDMS.API.Controllers;
using MDMS.Application.DTOs.Map;
using MDMS.Application.DTOs.Meters;
using MDMS.Application.DTOs.Users;
using MDMS.Application.DTOs.Zones;
using MDMS.Application.Services;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Tests.Fakes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.Tests;

public class AuthorizationIsolationTests
{
    [Fact]
    public async Task UsersController_EnforcesRoleAndZoneIsolation()
    {
        var zone1Id = Guid.NewGuid();
        var zone2Id = Guid.NewGuid();
        var customerZone1 = new User { FullName = "C1", Email = "c1@mdms.com", Role = UserRole.Customer, ZoneId = zone1Id };
        var customerZone2 = new User { FullName = "C2", Email = "c2@mdms.com", Role = UserRole.Customer, ZoneId = zone2Id };

        var userRepo = new FakeUserRepository();
        userRepo.Users.AddRange([customerZone1, customerZone2]);

        var userService = new UserService(userRepo, new FakeZoneRepository(), new FakeAuthService(), new FakeAuditLogService());

        // ZoneAdmin of Zone 1 cannot read Zone 2 user or query Zone 2 directly.
        var zoneAdminCurrent = new FakeCurrentUserService { UserId = Guid.NewGuid(), Role = UserRole.ZoneAdmin, ZoneId = zone1Id };
        var zoneAdminController = new UsersController(userService, zoneAdminCurrent);

        Assert.IsType<ForbidResult>(await zoneAdminController.GetById(customerZone2.Id));
        Assert.IsType<ForbidResult>(await zoneAdminController.GetByZone(zone2Id));
        Assert.IsType<OkObjectResult>(await zoneAdminController.GetById(customerZone1.Id));

        // Customer cannot read another customer's record.
        var customerCurrent = new FakeCurrentUserService { UserId = customerZone1.Id, Role = UserRole.Customer, ZoneId = zone1Id };
        var customerController = new UsersController(userService, customerCurrent);

        Assert.IsType<ForbidResult>(await customerController.GetById(customerZone2.Id));
        Assert.IsType<OkObjectResult>(await customerController.GetById(customerZone1.Id));
    }

    [Fact]
    public async Task MetersController_EnforcesCustomerAndZoneIsolation()
    {
        var zone1Id = Guid.NewGuid();
        var zone2Id = Guid.NewGuid();
        var customer1Id = Guid.NewGuid();
        var customer2Id = Guid.NewGuid();

        var meter1 = new Meter { MeterNumber = "MTR-1", CustomerId = customer1Id, ZoneId = zone1Id, Status = MeterStatus.Active };
        var meter2 = new Meter { MeterNumber = "MTR-2", CustomerId = customer2Id, ZoneId = zone2Id, Status = MeterStatus.Active };

        var meterRepo = new FakeMeterRepository();
        meterRepo.Meters.AddRange([meter1, meter2]);

        var userRepo = new FakeUserRepository();
        userRepo.Users.Add(new User { Id = customer1Id, ZoneId = zone1Id, Role = UserRole.Customer });
        userRepo.Users.Add(new User { Id = customer2Id, ZoneId = zone2Id, Role = UserRole.Customer });

        var meterService = new MeterService(meterRepo, userRepo, new FakeZoneRepository(), new FakeAuditLogService());
        var userService = new UserService(userRepo, new FakeZoneRepository(), new FakeAuthService(), new FakeAuditLogService());

        // ZoneAdmin sees only Zone 1 meters.
        var zoneAdminController = new MetersController(
            meterService,
            userService,
            new FakeCurrentUserService { UserId = Guid.NewGuid(), Role = UserRole.ZoneAdmin, ZoneId = zone1Id });

        var zoneAdminGetAll = Assert.IsType<OkObjectResult>(await zoneAdminController.GetAll());
        var zoneAdminMeters = Assert.IsAssignableFrom<IEnumerable<MeterDto>>(zoneAdminGetAll.Value);
        Assert.Single(zoneAdminMeters);
        Assert.Equal("MTR-1", zoneAdminMeters.First().MeterNumber);
        Assert.IsType<ForbidResult>(await zoneAdminController.GetById(meter2.Id));

        // Customer sees only their own meter.
        var customerController = new MetersController(
            meterService,
            userService,
            new FakeCurrentUserService { UserId = customer1Id, Role = UserRole.Customer, ZoneId = zone1Id });

        var customerGetAll = Assert.IsType<OkObjectResult>(await customerController.GetAll());
        var customerMeters = Assert.IsAssignableFrom<IEnumerable<MeterDto>>(customerGetAll.Value);
        Assert.Single(customerMeters);
        Assert.Equal(meter1.Id, customerMeters.First().Id);
        Assert.IsType<ForbidResult>(await customerController.GetById(meter2.Id));
    }

    [Fact]
    public async Task MapController_FiltersAdminAndOtherCustomerDetails()
    {
        var zone1 = new Zone { Name = "Mangalore Zone", Location = "Mangalore", Pincode = "575001", IsActive = true, AssignedAdmin = new User { FullName = "Zone1 Admin" } };
        var zone2 = new Zone { Name = "Bangalore Zone", Location = "Bangalore", Pincode = "560001", IsActive = true };

        var cust1 = new User { FullName = "Alice", Role = UserRole.Customer, ZoneId = zone1.Id };
        var cust2 = new User { FullName = "Bob", Role = UserRole.Customer, ZoneId = zone1.Id };

        var m1 = new Meter { MeterNumber = "MTR-A", CustomerId = cust1.Id, Customer = cust1, ZoneId = zone1.Id, Zone = zone1, Status = MeterStatus.Active };
        var m2 = new Meter { MeterNumber = "MTR-B", CustomerId = cust2.Id, Customer = cust2, ZoneId = zone1.Id, Zone = zone1, Status = MeterStatus.Active };

        var zoneRepo = new FakeZoneRepository();
        zoneRepo.Zones.AddRange([zone1, zone2]);

        var meterRepo = new FakeMeterRepository();
        meterRepo.Meters.AddRange([m1, m2]);

        var mapService = new MapService(zoneRepo, meterRepo, new FakeAlertRepository());

        // Customer 1 sees only Zone 1, only their own meter MTR-A, and no AssignedAdminName.
        var customerController = new MapController(
            mapService,
            new FakeCurrentUserService { UserId = cust1.Id, Role = UserRole.Customer, ZoneId = zone1.Id });

        var ok = Assert.IsType<OkObjectResult>(await customerController.GetOverview());
        var map = Assert.IsType<EnterpriseMapDto>(ok.Value);
        Assert.Single(map.Zones);
        Assert.Null(map.Zones[0].AssignedAdminName);
        Assert.Single(map.Meters);
        Assert.Equal("MTR-A", map.Meters[0].MeterNumber);
        Assert.Null(map.Meters[0].CustomerName);

        // Customer cannot inspect Zone 2 map details.
        var forbidResult = await customerController.GetZoneDetails(zone2.Id);
        var objectResult = Assert.IsType<ObjectResult>(forbidResult);
        Assert.Equal(StatusCodes.Status403Forbidden, objectResult.StatusCode);
    }
}
