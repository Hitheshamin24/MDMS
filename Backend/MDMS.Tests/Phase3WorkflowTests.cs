using MDMS.API.Controllers;
using MDMS.Application.Common;
using MDMS.Application.DTOs.Alerts;
using MDMS.Application.DTOs.Bills;
using MDMS.Application.DTOs.MeterCommands;
using MDMS.Application.DTOs.Payments;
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

public class Phase3WorkflowTests
{
    private sealed class IntegratedRepository :
        IBulkMeterCommandRepository,
        IMeterRepository,
        IMeterReadingRepository,
        IBillRepository,
        IPaymentRepository
    {
        public List<Meter> Meters { get; } = new();
        public List<MeterReading> Readings { get; } = new();
        public List<BulkCommandRequest> BulkRequests { get; } = new();
        public List<Bill> Bills { get; } = new();
        public List<Payment> Payments { get; } = new();

        public Task AddRequestAsync(BulkCommandRequest request)
        {
            foreach (var cmd in request.Commands)
            {
                cmd.BulkCommandRequestId = request.Id;
                cmd.BulkCommandRequest = request;
                cmd.Meter = Meters.First(m => m.Id == cmd.MeterId);
            }
            BulkRequests.Add(request);
            return Task.CompletedTask;
        }

        public Task<List<Meter>> GetMetersByIdsAsync(IReadOnlyCollection<Guid> meterIds) =>
            Task.FromResult(Meters.Where(m => meterIds.Contains(m.Id)).ToList());

        public Task<BulkCommandRequest?> GetRequestByIdAsync(Guid requestId) =>
            Task.FromResult(BulkRequests.FirstOrDefault(r => r.Id == requestId));

        public Task<List<BulkCommandRequest>> GetRequestsAsync(Guid? zoneId = null) =>
            Task.FromResult(BulkRequests.Where(r => !zoneId.HasValue || r.Commands.Any(c => c.Meter.ZoneId == zoneId)).ToList());

        public Task<List<MeterCommand>> GetCommandsByRequestIdAsync(Guid requestId) =>
            Task.FromResult(BulkRequests.FirstOrDefault(r => r.Id == requestId)?.Commands.ToList() ?? new List<MeterCommand>());

        public Task MarkCommandsQueuedAsync(IReadOnlyCollection<Guid> commandIds, CancellationToken cancellationToken = default)
        {
            foreach (var cmd in BulkRequests.SelectMany(r => r.Commands).Where(c => commandIds.Contains(c.Id) && c.Status == MeterCommandStatus.Pending))
            {
                cmd.Status = MeterCommandStatus.Queued;
                cmd.UpdatedAt = DateTime.UtcNow;
            }
            return Task.CompletedTask;
        }

        public Task<MeterCommand?> GetCommandForExecutionAsync(Guid commandId, CancellationToken cancellationToken = default) =>
            Task.FromResult(BulkRequests.SelectMany(r => r.Commands).FirstOrDefault(c => c.Id == commandId));

        public Task<decimal?> GetLatestReadingValueAsync(Guid meterId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Readings.Where(r => r.MeterId == meterId).OrderByDescending(r => r.ReadingTimeStamp).Select(r => (decimal?)r.ReadingValue).FirstOrDefault());

        public Task AddMeterReadingAsync(MeterReading reading, CancellationToken cancellationToken = default)
        {
            Readings.Add(reading);
            return Task.CompletedTask;
        }

        public Task SaveChangesAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<Meter?> GetByIdAsync(Guid id) => Task.FromResult(Meters.FirstOrDefault(m => m.Id == id));
        public Task<IEnumerable<Meter>> GetAllAsync() => Task.FromResult<IEnumerable<Meter>>(Meters);
        public Task<PagedResult<Meter>> GetPagedAsync(Application.DTOs.Meters.MeterQueryRequest query) =>
            Task.FromResult(PagedResult<Meter>.Create(Meters, Meters.Count, 1, 20));
        public Task<IEnumerable<Meter>> GetByCustomerIdAsync(Guid customerId) =>
            Task.FromResult<IEnumerable<Meter>>(Meters.Where(m => m.CustomerId == customerId));
        public Task<IEnumerable<Meter>> GetByZoneIdAsync(Guid zoneId) =>
            Task.FromResult<IEnumerable<Meter>>(Meters.Where(m => m.ZoneId == zoneId));
        public Task<bool> ExistsByMeterNumberAsync(string meterNumber, Guid? excludeMeterId = null) =>
            Task.FromResult(Meters.Any(m => m.MeterNumber == meterNumber && m.Id != excludeMeterId));
        public Task AddAsync(Meter meter) { Meters.Add(meter); return Task.CompletedTask; }
        public Task UpdateAsync(Meter meter) => Task.CompletedTask;

        Task<MeterReading?> IMeterReadingRepository.GetByIdAsync(Guid id) =>
            Task.FromResult(Readings.FirstOrDefault(r => r.Id == id));
        Task<IEnumerable<MeterReading>> IMeterReadingRepository.GetAllAsync() =>
            Task.FromResult<IEnumerable<MeterReading>>(Readings);
        public Task<IEnumerable<MeterReading>> GetByMeterIdAsync(Guid meterId) =>
            Task.FromResult<IEnumerable<MeterReading>>(Readings.Where(r => r.MeterId == meterId));
        Task<IEnumerable<MeterReading>> IMeterReadingRepository.GetByZoneIdAsync(Guid zoneId) =>
            Task.FromResult<IEnumerable<MeterReading>>(Readings);
        Task<IEnumerable<MeterReading>> IMeterReadingRepository.GetByCustomerIdAsync(Guid customerId) =>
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

        Task<Bill?> IBillRepository.GetByIdAsync(Guid id) => Task.FromResult(Bills.FirstOrDefault(b => b.Id == id));
        Task<IEnumerable<Bill>> IBillRepository.GetAllAsync() => Task.FromResult<IEnumerable<Bill>>(Bills);
        public Task<PagedResult<Bill>> GetPagedAsync(BillQueryRequest query) =>
            Task.FromResult(PagedResult<Bill>.Create(Bills, Bills.Count, 1, 20));
        Task<IEnumerable<Bill>> IBillRepository.GetByCustomerIdAsync(Guid customerId) =>
            Task.FromResult<IEnumerable<Bill>>(Bills.Where(b => b.CustomerId == customerId));
        Task<IEnumerable<Bill>> IBillRepository.GetByZoneIdAsync(Guid zoneId) =>
            Task.FromResult<IEnumerable<Bill>>(Bills.Where(b => b.Meter?.ZoneId == zoneId));
        Task<IEnumerable<Bill>> IBillRepository.GetByMeterIdAsync(Guid meterId) =>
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
        public Task AddRangeAsync(IEnumerable<Bill> bills) { Bills.AddRange(bills); return Task.CompletedTask; }

        public Task<Bill?> GetBillWithPaymentsAsync(Guid billId)
        {
            var bill = Bills.FirstOrDefault(b => b.Id == billId);
            if (bill is not null)
                bill.Payments = Payments.Where(p => p.BillId == bill.Id).ToList();
            return Task.FromResult(bill);
        }

        public Task<List<Payment>> GetByBillIdAsync(Guid billId) =>
            Task.FromResult(Payments.Where(p => p.BillId == billId).ToList());

        public Task RecordPaymentAndUpdateBillAsync(Payment payment, Bill bill)
        {
            Payments.Add(payment);
            bill.Payments = Payments.Where(p => p.BillId == bill.Id).ToList();
            return Task.CompletedTask;
        }
    }

    private sealed class CapturingPublisher : IMeterCommandPublisher
    {
        public List<MeterCommandMessage> Messages { get; } = new();

        public Task<IReadOnlyList<Guid>> PublishCommandsAsync(
            IReadOnlyCollection<MeterCommandMessage> messages,
            CancellationToken cancellationToken = default)
        {
            Messages.AddRange(messages);
            return Task.FromResult<IReadOnlyList<Guid>>(messages.Select(m => m.CommandId).ToList());
        }
    }

    private sealed class FixedIncrementSimulator : IMeterCommandSimulator
    {
        public decimal Increment { get; set; } = 350m;

        public Task<string> SimulatePingAsync(Meter meter, CancellationToken cancellationToken = default) =>
            Task.FromResult($"Ping OK: {meter.MeterNumber}");

        public Task<decimal> SimulateNextReadingAsync(Meter meter, decimal? latestReadingValue, CancellationToken cancellationToken = default) =>
            Task.FromResult((latestReadingValue ?? 1000m) + Increment);
    }

    [Fact]
    public async Task EndToEndPhase3Flow_BulkCommandToWorkerToAlertToBillToMockPayment()
    {
        var repo = new IntegratedRepository();
        var alertRepo = new FakeAlertRepository();
        var zoneSettingsRepo = new FakeZoneSettingsRepository();
        var publisher = new CapturingPublisher();
        var simulator = new FixedIncrementSimulator { Increment = 350m };
        var audit = new FakeAuditLogService();

        var zone = new Zone { Name = "Coastal Zone", IsActive = true };
        var customer = new User { FullName = "Asha Rao", Email = "asha@mdms.com", Role = UserRole.Customer, ZoneId = zone.Id };
        var adminId = Guid.NewGuid();
        var meter = new Meter
        {
            MeterNumber = "MTR-E2E-1",
            ZoneId = zone.Id,
            Zone = zone,
            CustomerId = customer.Id,
            Customer = customer,
            Status = MeterStatus.Active
        };
        repo.Meters.Add(meter);
        zoneSettingsRepo.Settings.Add(new ZoneSettings { ZoneId = zone.Id, HighConsumptionThreshold = 300m });

        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        repo.Readings.Add(new MeterReading
        {
            MeterId = meter.Id,
            ReadingValue = 1000m,
            ReadingTimeStamp = monthStart.AddDays(-1),
            Source = ReadingSource.Automated
        });

        var alertService = new AlertService(
            alertRepo,
            zoneSettingsRepo,
            repo,
            Options.Create(new AlertSettings { DefaultHighConsumptionThreshold = 300m }),
            audit,
            NullLogger<AlertService>.Instance);

        var bulkService = new BulkMeterCommandService(repo, publisher, audit, NullLogger<BulkMeterCommandService>.Instance);
        var processor = new MeterCommandProcessor(repo, simulator, alertService, NullLogger<MeterCommandProcessor>.Instance);
        var billService = new BillService(
            repo,
            repo,
            repo,
            alertService,
            Options.Create(new BillingSettings { FixedTariffPerKwh = 6.5m, DueDaysAfterBillingMonth = 14 }),
            audit,
            NullLogger<BillService>.Instance);
        var paymentService = new PaymentService(repo, audit, NullLogger<PaymentService>.Instance);

        // 1. Admin creates bulk RequestLatestReading command -> persisted & published.
        var commandController = new MeterCommandsController(
            bulkService,
            new FakeCurrentUserService { UserId = adminId, Role = UserRole.ZoneAdmin, ZoneId = zone.Id });

        var createdAction = await commandController.CreateBulkCommand(new BulkMeterCommandRequestDto
        {
            CommandType = MeterCommandType.RequestLatestReading,
            MeterIds = [meter.Id]
        });
        var created = Assert.IsType<CreatedAtActionResult>(createdAction);
        var bulkResponse = Assert.IsType<BulkMeterCommandResponseDto>(created.Value);
        Assert.Equal(1, bulkResponse.QueuedCount);
        var message = Assert.Single(publisher.Messages);

        // 2. Worker executes queued command -> adds reading 1350 (delta 350 > 300) and triggers HighConsumption alert.
        var outcome = await processor.ProcessAsync(message, maxRetries: 3);
        Assert.Equal(CommandProcessOutcome.Succeeded, outcome);
        Assert.Equal(2, repo.Readings.Count);
        Assert.Single(alertRepo.Alerts);
        Assert.Equal(AlertType.HighConsumption, alertRepo.Alerts[0].Type);

        var statusOk = Assert.IsType<OkObjectResult>(await commandController.GetRequestStatus(bulkResponse.RequestId));
        var statusDto = Assert.IsType<BulkCommandRequestStatusDto>(statusOk.Value);
        Assert.Equal("Completed", statusDto.OverallStatus);
        Assert.Equal(1, statusDto.SucceededCount);

        // 3. Admin generates bill for current month -> 350 kWh * 6.5 = 2275.00, duplicate alert suppressed, duplicate bill blocked.
        var billingController = new BillingController(
            billService,
            new FakeCurrentUserService { UserId = adminId, Role = UserRole.ZoneAdmin, ZoneId = zone.Id });

        var billOk = Assert.IsType<OkObjectResult>(await billingController.Generate(new GenerateBillRequest
        {
            Year = now.Year,
            Month = now.Month,
            MeterId = meter.Id
        }));
        var genDto = Assert.IsType<GenerateBillsResponseDto>(billOk.Value);
        Assert.Equal(1, genDto.GeneratedCount);
        Assert.Equal(2275.00m, genDto.GeneratedBills[0].Amount);
        Assert.Single(alertRepo.Alerts); // No duplicate alert created during billing.

        var dupBillResult = await billingController.Generate(new GenerateBillRequest
        {
            Year = now.Year,
            Month = now.Month,
            MeterId = meter.Id
        });
        var conflictObj = Assert.IsType<ConflictObjectResult>(dupBillResult);
        Assert.Equal(StatusCodes.Status409Conflict, conflictObj.StatusCode);

        // 4. Customer simulates payment failure, then payment success, then duplicate attempt is blocked.
        var billsController = new BillsController(
            billService,
            paymentService,
            new MeterService(repo, new FakeUserRepository(), new FakeZoneRepository(), audit),
            new UserService(new FakeUserRepository(), new FakeZoneRepository(), new FakeAuthService(), audit),
            new FakeCurrentUserService { UserId = customer.Id, Role = UserRole.Customer, ZoneId = zone.Id });

        var billId = genDto.GeneratedBills[0].Id;

        var failPay = Assert.IsType<OkObjectResult>(await billsController.ProcessMockPayment(billId, new MockPaymentRequest
        {
            Method = PaymentMethod.Card,
            SimulateSuccess = false,
            FailureReason = "Bank timeout"
        }));
        var failDto = Assert.IsType<PaymentDto>(failPay.Value);
        Assert.Equal(PaymentStatus.Failed, failDto.Status);
        Assert.Equal(BillStatus.Pending, failDto.BillStatus);

        var okPay = Assert.IsType<OkObjectResult>(await billsController.ProcessMockPayment(billId, new MockPaymentRequest
        {
            Method = PaymentMethod.UPI,
            SimulateSuccess = true
        }));
        var okDto = Assert.IsType<PaymentDto>(okPay.Value);
        Assert.Equal(PaymentStatus.Succeeded, okDto.Status);
        Assert.Equal(BillStatus.Paid, okDto.BillStatus);

        var dupPay = Assert.IsType<ConflictObjectResult>(await billsController.ProcessMockPayment(billId, new MockPaymentRequest
        {
            Method = PaymentMethod.UPI,
            SimulateSuccess = true
        }));
        Assert.Equal(StatusCodes.Status409Conflict, dupPay.StatusCode);
    }
}
