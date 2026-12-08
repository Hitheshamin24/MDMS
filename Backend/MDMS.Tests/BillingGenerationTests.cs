using MDMS.API.Controllers;
using MDMS.Application.Common;
using MDMS.Application.DTOs.Bills;
using MDMS.Application.Interfaces;
using MDMS.Application.Services;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using MDMS.Tests.Fakes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MDMS.Tests;

public class BillingGenerationTests
{
    private sealed class FakeBillRepository : IBillRepository
    {
        public List<Bill> Bills { get; } = new();

        public Task<Bill?> GetByIdAsync(Guid id) => Task.FromResult(Bills.FirstOrDefault(b => b.Id == id));
        public Task<IEnumerable<Bill>> GetAllAsync() => Task.FromResult<IEnumerable<Bill>>(Bills);
        public Task<PagedResult<Bill>> GetPagedAsync(BillQueryRequest query) =>
            Task.FromResult(PagedResult<Bill>.Create(Bills, Bills.Count, 1, 20));
        public Task<IEnumerable<Bill>> GetByCustomerIdAsync(Guid customerId) =>
            Task.FromResult<IEnumerable<Bill>>(Bills.Where(b => b.CustomerId == customerId));
        public Task<IEnumerable<Bill>> GetByZoneIdAsync(Guid zoneId) =>
            Task.FromResult<IEnumerable<Bill>>(Bills.Where(b => b.Meter?.ZoneId == zoneId));
        public Task<IEnumerable<Bill>> GetByMeterIdAsync(Guid meterId) =>
            Task.FromResult<IEnumerable<Bill>>(Bills.Where(b => b.MeterId == meterId));
        public Task<IEnumerable<Bill>> GetByStatusAsync(BillStatus status) =>
            Task.FromResult<IEnumerable<Bill>>(Bills.Where(b => b.Status == status));
        public Task<IEnumerable<Bill>> GetByZoneIdAndStatusAsync(Guid zoneId, BillStatus status) =>
            Task.FromResult<IEnumerable<Bill>>(Bills.Where(b => b.Meter?.ZoneId == zoneId && b.Status == status));
        public Task<IEnumerable<Bill>> GetByCustomerIdAndStatusAsync(Guid customerId, BillStatus status) =>
            Task.FromResult<IEnumerable<Bill>>(Bills.Where(b => b.CustomerId == customerId && b.Status == status));

        public Task<bool> ExistsForMeterAndMonthAsync(Guid meterId, DateTime billingMonthUtc) =>
            Task.FromResult(Bills.Any(b => b.MeterId == meterId && b.BillingMonth == billingMonthUtc));

        public Task<HashSet<Guid>> GetMeterIdsWithBillForMonthAsync(DateTime billingMonthUtc) =>
            Task.FromResult(Bills.Where(b => b.BillingMonth == billingMonthUtc).Select(b => b.MeterId).ToHashSet());

        public Task AddRangeAsync(IEnumerable<Bill> bills)
        {
            Bills.AddRange(bills);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeMeterReadingRepository : IMeterReadingRepository
    {
        public List<MeterReading> Readings { get; } = new();

        public Task<MeterReading?> GetByIdAsync(Guid id) => Task.FromResult(Readings.FirstOrDefault(r => r.Id == id));
        public Task<IEnumerable<MeterReading>> GetAllAsync() => Task.FromResult<IEnumerable<MeterReading>>(Readings);
        public Task<IEnumerable<MeterReading>> GetByMeterIdAsync(Guid meterId) =>
            Task.FromResult<IEnumerable<MeterReading>>(Readings.Where(r => r.MeterId == meterId));
        public Task<IEnumerable<MeterReading>> GetByZoneIdAsync(Guid zoneId) =>
            Task.FromResult<IEnumerable<MeterReading>>(Readings);
        public Task<IEnumerable<MeterReading>> GetByCustomerIdAsync(Guid customerId) =>
            Task.FromResult<IEnumerable<MeterReading>>(Readings);

        public Task<IEnumerable<MeterReading>> GetByMeterIdAndDateRangeAsync(Guid meterId, DateTime startDate, DateTime endDate) =>
            Task.FromResult<IEnumerable<MeterReading>>(Readings
                .Where(r => r.MeterId == meterId && r.ReadingTimeStamp >= startDate && r.ReadingTimeStamp <= endDate)
                .OrderBy(r => r.ReadingTimeStamp)
                .ToList());

        public Task<MeterReading?> GetLatestReadingBeforeAsync(Guid meterId, DateTime beforeUtc) =>
            Task.FromResult(Readings
                .Where(r => r.MeterId == meterId && r.ReadingTimeStamp < beforeUtc)
                .OrderByDescending(r => r.ReadingTimeStamp)
                .FirstOrDefault());
    }

    private static (BillService Service, FakeBillRepository BillRepo, FakeMeterRepository MeterRepo, FakeMeterReadingRepository ReadingRepo, FakeAuditLogService Audit)
        CreateSut(decimal fixedTariff = 6.5m)
    {
        var billRepo = new FakeBillRepository();
        var meterRepo = new FakeMeterRepository();
        var readingRepo = new FakeMeterReadingRepository();
        var alertRepo = new FakeAlertRepository();
        var zoneSettingsRepo = new FakeZoneSettingsRepository();
        var audit = new FakeAuditLogService();
        var alertService = new AlertService(
            alertRepo,
            zoneSettingsRepo,
            meterRepo,
            Options.Create(new AlertSettings { DefaultHighConsumptionThreshold = 300m }),
            audit,
            NullLogger<AlertService>.Instance);

        var options = Options.Create(new BillingSettings
        {
            FixedTariffPerKwh = fixedTariff,
            DueDaysAfterBillingMonth = 14
        });

        var service = new BillService(billRepo, meterRepo, readingRepo, alertService, options, audit, NullLogger<BillService>.Instance);
        return (service, billRepo, meterRepo, readingRepo, audit);
    }

    [Fact]
    public async Task GenerateBills_CalculatesConsumptionFromPriorAndCurrentReadings()
    {
        var (service, billRepo, meterRepo, readingRepo, audit) = CreateSut(fixedTariff: 7.0m);
        var zoneId = Guid.NewGuid();
        var customer = new User { FullName = "Customer One", Role = UserRole.Customer, ZoneId = zoneId };
        var meter = new Meter
        {
            MeterNumber = "MTR-BILL-1",
            CustomerId = customer.Id,
            Customer = customer,
            ZoneId = zoneId,
            Status = MeterStatus.Active
        };
        meterRepo.Meters.Add(meter);

        // Prior month closing reading = 1000.00 kWh
        readingRepo.Readings.Add(new MeterReading
        {
            MeterId = meter.Id,
            ReadingValue = 1000m,
            ReadingTimeStamp = new DateTime(2026, 10, 31, 23, 0, 0, DateTimeKind.Utc),
            Source = ReadingSource.Automated
        });

        // November readings: 1050 on Nov 10, 1120 on Nov 25 -> total consumption = 120 kWh
        readingRepo.Readings.AddRange([
            new MeterReading
            {
                MeterId = meter.Id,
                ReadingValue = 1050m,
                ReadingTimeStamp = new DateTime(2026, 11, 10, 12, 0, 0, DateTimeKind.Utc),
                Source = ReadingSource.Automated
            },
            new MeterReading
            {
                MeterId = meter.Id,
                ReadingValue = 1120m,
                ReadingTimeStamp = new DateTime(2026, 11, 25, 12, 0, 0, DateTimeKind.Utc),
                Source = ReadingSource.Automated
            }
        ]);

        var result = await service.GenerateBillsAsync(
            new GenerateBillRequest { Year = 2026, Month = 11, MeterId = meter.Id },
            Guid.NewGuid(),
            UserRole.EnterpriseAdmin,
            null);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Data);
        Assert.Equal(1, result.Data!.GeneratedCount);
        Assert.Equal(7.0m, result.Data.TariffPerKwh);

        var bill = Assert.Single(billRepo.Bills);
        Assert.Equal(840.00m, bill.Amount); // 120 kWh * 7.0
        Assert.Equal(2, bill.BillDays.Count);
        Assert.Equal(120m, result.Data.GeneratedBills[0].TotalConsumption);
        Assert.Contains(audit.Logs, l => l.Action == "Generate" && l.Resource == "Bill");
    }

    [Fact]
    public async Task GenerateBills_PreventsDuplicateBillForSamePeriod()
    {
        var (service, billRepo, meterRepo, readingRepo, _) = CreateSut(fixedTariff: 6.5m);
        var zoneId = Guid.NewGuid();
        var meter = new Meter { MeterNumber = "MTR-DUP-1", CustomerId = Guid.NewGuid(), ZoneId = zoneId, Status = MeterStatus.Active };
        meterRepo.Meters.Add(meter);

        readingRepo.Readings.AddRange([
            new MeterReading { MeterId = meter.Id, ReadingValue = 500m, ReadingTimeStamp = new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc) },
            new MeterReading { MeterId = meter.Id, ReadingValue = 540m, ReadingTimeStamp = new DateTime(2026, 12, 5, 8, 0, 0, DateTimeKind.Utc) }
        ]);

        var first = await service.GenerateBillsAsync(
            new GenerateBillRequest { Year = 2026, Month = 12, MeterId = meter.Id },
            Guid.NewGuid(),
            UserRole.EnterpriseAdmin,
            null);
        Assert.True(first.Succeeded);
        Assert.Single(billRepo.Bills);
        Assert.Equal(260.00m, billRepo.Bills[0].Amount); // 40 kWh * 6.5

        var duplicate = await service.GenerateBillsAsync(
            new GenerateBillRequest { Year = 2026, Month = 12, MeterId = meter.Id },
            Guid.NewGuid(),
            UserRole.EnterpriseAdmin,
            null);
        Assert.False(duplicate.Succeeded);
        Assert.Equal(ServiceErrorType.Conflict, duplicate.ErrorType);
        Assert.Single(billRepo.Bills);
    }

    [Fact]
    public async Task GenerateBills_EnforcesRoleAndZoneIsolation_AndControllerMapsErrors()
    {
        var (service, _, meterRepo, readingRepo, _) = CreateSut();
        var zone1 = Guid.NewGuid();
        var zone2 = Guid.NewGuid();

        var meterZ1 = new Meter { MeterNumber = "MTR-Z1", CustomerId = Guid.NewGuid(), ZoneId = zone1, Status = MeterStatus.Active };
        var meterZ2 = new Meter { MeterNumber = "MTR-Z2", CustomerId = Guid.NewGuid(), ZoneId = zone2, Status = MeterStatus.Active };
        meterRepo.Meters.AddRange([meterZ1, meterZ2]);

        readingRepo.Readings.AddRange([
            new MeterReading { MeterId = meterZ1.Id, ReadingValue = 100m, ReadingTimeStamp = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc) },
            new MeterReading { MeterId = meterZ1.Id, ReadingValue = 110m, ReadingTimeStamp = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc) },
            new MeterReading { MeterId = meterZ2.Id, ReadingValue = 200m, ReadingTimeStamp = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc) },
            new MeterReading { MeterId = meterZ2.Id, ReadingValue = 220m, ReadingTimeStamp = new DateTime(2026, 12, 2, 10, 0, 0, DateTimeKind.Utc) }
        ]);

        // Customer is forbidden.
        var customerAttempt = await service.GenerateBillsAsync(
            new GenerateBillRequest { Year = 2026, Month = 12 },
            Guid.NewGuid(),
            UserRole.Customer,
            zone1);
        Assert.False(customerAttempt.Succeeded);
        Assert.Equal(ServiceErrorType.Forbidden, customerAttempt.ErrorType);

        // ZoneAdmin of zone1 cannot request zone2 via BillingController.
        var controller = new BillingController(
            service,
            new FakeCurrentUserService { UserId = Guid.NewGuid(), Role = UserRole.ZoneAdmin, ZoneId = zone1 });

        var forbidden = await controller.Generate(new GenerateBillRequest { Year = 2026, Month = 12, ZoneId = zone2 });
        var forbiddenObj = Assert.IsType<ObjectResult>(forbidden);
        Assert.Equal(StatusCodes.Status403Forbidden, forbiddenObj.StatusCode);

        // ZoneAdmin of zone1 generates only for zone1.
        var okAction = await controller.Generate(new GenerateBillRequest { Year = 2026, Month = 12 });
        var okResult = Assert.IsType<OkObjectResult>(okAction);
        var response = Assert.IsType<GenerateBillsResponseDto>(okResult.Value);
        Assert.Equal(1, response.GeneratedCount);
        Assert.Equal(meterZ1.Id, response.GeneratedBills[0].MeterId);
    }
}
