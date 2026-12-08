using MDMS.Application.Common;
using MDMS.Application.DTOs.Bills;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace MDMS.Application.Services;

public class BillService : IBillService
{
    private readonly IBillRepository _billRepository;
    private readonly IMeterRepository _meterRepository;
    private readonly IMeterReadingRepository _readingRepository;
    private readonly IAlertService _alertService;
    private readonly BillingSettings _billingSettings;
    private readonly IAuditLogService _auditLogService;
    private readonly ILogger<BillService> _logger;

    public BillService(
        IBillRepository billRepository,
        IMeterRepository meterRepository,
        IMeterReadingRepository readingRepository,
        IAlertService alertService,
        IOptions<BillingSettings> billingSettings,
        IAuditLogService auditLogService,
        ILogger<BillService> logger)
    {
        _billRepository = billRepository;
        _meterRepository = meterRepository;
        _readingRepository = readingRepository;
        _alertService = alertService;
        _billingSettings = billingSettings.Value;
        _auditLogService = auditLogService;
        _logger = logger;
    }

    public async Task<BillDto?> GetByIdAsync(Guid id)
    {
        var bill = await _billRepository.GetByIdAsync(id);

        return bill is null ? null : MapToDto(bill);
    }

    public async Task<IEnumerable<BillDto>> GetAllAsync()
    {
        var bills = await _billRepository.GetAllAsync();

        return bills.Select(MapToDto);
    }

    public async Task<PagedResult<BillDto>> GetPagedAsync(BillQueryRequest query)
    {
        var paged = await _billRepository.GetPagedAsync(query);

        return PagedResult<BillDto>.Create(
            paged.Items.Select(MapToDto).ToList(),
            paged.TotalCount,
            paged.Page,
            paged.PageSize);
    }

    public async Task<IEnumerable<BillDto>> GetByCustomerIdAsync(Guid customerId)
    {
        var bills = await _billRepository.GetByCustomerIdAsync(customerId);

        return bills.Select(MapToDto);
    }

    public async Task<IEnumerable<BillDto>> GetByZoneIdAsync(Guid zoneId)
    {
        var bills = await _billRepository.GetByZoneIdAsync(zoneId);

        return bills.Select(MapToDto);
    }

    public async Task<IEnumerable<BillDto>> GetByMeterIdAsync(Guid meterId)
    {
        var bills = await _billRepository.GetByMeterIdAsync(meterId);

        return bills.Select(MapToDto);
    }

    public async Task<IEnumerable<BillDto>> GetByStatusAsync(BillStatus status)
    {
        var bills = await _billRepository.GetByStatusAsync(status);

        return bills.Select(MapToDto);
    }

    public async Task<IEnumerable<BillDto>> GetByZoneIdAndStatusAsync(Guid zoneId, BillStatus status)
    {
        var bills = await _billRepository.GetByZoneIdAndStatusAsync(zoneId, status);

        return bills.Select(MapToDto);
    }

    public async Task<IEnumerable<BillDto>> GetByCustomerIdAndStatusAsync(Guid customerId, BillStatus status)
    {
        var bills = await _billRepository.GetByCustomerIdAndStatusAsync(customerId, status);

        return bills.Select(MapToDto);
    }

    public async Task<ServiceResult<GenerateBillsResponseDto>> GenerateBillsAsync(
        GenerateBillRequest request,
        Guid? actorUserId,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (actorRole != UserRole.EnterpriseAdmin && actorRole != UserRole.ZoneAdmin)
        {
            return ServiceResult<GenerateBillsResponseDto>.Failure(
                "Only EnterpriseAdmin and ZoneAdmin users can generate bills.",
                ServiceErrorType.Forbidden);
        }

        if (actorRole == UserRole.ZoneAdmin)
        {
            if (actorZoneId is not Guid adminZoneId || adminZoneId == Guid.Empty)
            {
                return ServiceResult<GenerateBillsResponseDto>.Failure(
                    "ZoneAdmin must be assigned to a valid zone.",
                    ServiceErrorType.Forbidden);
            }

            if (request.ZoneId.HasValue && request.ZoneId.Value != adminZoneId)
            {
                return ServiceResult<GenerateBillsResponseDto>.Failure(
                    "ZoneAdmins can only generate bills for their assigned zone.",
                    ServiceErrorType.Forbidden);
            }
        }

        if (request.Year < 2000 || request.Year > 2100 || request.Month < 1 || request.Month > 12)
        {
            return ServiceResult<GenerateBillsResponseDto>.Failure(
                "Invalid billing year or month.",
                ServiceErrorType.Validation);
        }

        if (_billingSettings.FixedTariffPerKwh <= 0)
        {
            return ServiceResult<GenerateBillsResponseDto>.Failure(
                "Configured fixed tariff per kWh must be greater than zero.",
                ServiceErrorType.Validation);
        }

        var tariff = _billingSettings.FixedTariffPerKwh;
        var billingMonthUtc = new DateTime(request.Year, request.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var periodEndUtc = billingMonthUtc.AddMonths(1);
        var dueDate = periodEndUtc.AddDays(Math.Max(1, _billingSettings.DueDaysAfterBillingMonth));

        var (meters, targetError) = await ResolveTargetMetersAsync(request, actorRole, actorZoneId);
        if (targetError is not null)
            return targetError;

        if (meters.Count == 0)
        {
            return ServiceResult<GenerateBillsResponseDto>.Failure(
                "No eligible meters found for billing.",
                ServiceErrorType.NotFound);
        }

        var existingBillMeterIds = await _billRepository.GetMeterIdsWithBillForMonthAsync(billingMonthUtc);
        var billsToCreate = new List<Bill>();
        var generatedMeterConsumptions = new List<(Meter Meter, decimal TotalConsumption)>();
        var generatedDtos = new List<BillDto>();
        var skippedDuplicateCount = 0;
        var skippedNoReadingsCount = 0;

        foreach (var meter in meters)
        {
            if (existingBillMeterIds.Contains(meter.Id))
            {
                skippedDuplicateCount++;
                continue;
            }

            var monthReadings = (await _readingRepository.GetByMeterIdAndDateRangeAsync(
                    meter.Id,
                    billingMonthUtc,
                    periodEndUtc.AddTicks(-1)))
                .OrderBy(r => r.ReadingTimeStamp)
                .ToList();

            if (monthReadings.Count == 0)
            {
                skippedNoReadingsCount++;
                continue;
            }

            var priorReading = await _readingRepository.GetLatestReadingBeforeAsync(meter.Id, billingMonthUtc);
            var (totalConsumption, billDays) = BuildBillDays(monthReadings, priorReading, tariff);

            var amount = Math.Round(totalConsumption * tariff, 2, MidpointRounding.AwayFromZero);
            var status = dueDate < DateTime.UtcNow.Date ? BillStatus.Overdue : BillStatus.Pending;

            var bill = new Bill
            {
                CustomerId = meter.CustomerId,
                MeterId = meter.Id,
                BillingMonth = billingMonthUtc,
                Amount = amount,
                DueDate = dueDate,
                Status = status,
                BillDays = billDays
            };

            billsToCreate.Add(bill);
            generatedMeterConsumptions.Add((meter, totalConsumption));
            generatedDtos.Add(new BillDto
            {
                Id = bill.Id,
                CustomerId = bill.CustomerId,
                CustomerName = meter.Customer?.FullName,
                MeterId = bill.MeterId,
                MeterNumber = meter.MeterNumber,
                BillingMonth = bill.BillingMonth,
                TotalConsumption = Math.Round(totalConsumption, 2),
                Amount = bill.Amount,
                DueDate = bill.DueDate,
                Status = bill.Status
            });
        }

        if (billsToCreate.Count == 0)
        {
            if (request.MeterId.HasValue && skippedDuplicateCount > 0)
            {
                return ServiceResult<GenerateBillsResponseDto>.Failure(
                    $"A bill already exists for meter '{meters[0].MeterNumber}' for {billingMonthUtc:yyyy-MM}.",
                    ServiceErrorType.Conflict);
            }

            if (request.MeterId.HasValue && skippedNoReadingsCount > 0)
            {
                return ServiceResult<GenerateBillsResponseDto>.Failure(
                    $"No meter readings found for meter '{meters[0].MeterNumber}' in {billingMonthUtc:yyyy-MM}.",
                    ServiceErrorType.Validation);
            }

            if (skippedDuplicateCount > 0 && skippedNoReadingsCount == 0)
            {
                return ServiceResult<GenerateBillsResponseDto>.Failure(
                    $"Bills already exist for all {skippedDuplicateCount} eligible meter(s) for {billingMonthUtc:yyyy-MM}.",
                    ServiceErrorType.Conflict);
            }
        }
        else
        {
            await _billRepository.AddRangeAsync(billsToCreate);
            await _auditLogService.LogAsync(actorUserId, "Generate", "Bill", "Success");

            foreach (var (meter, totalConsumption) in generatedMeterConsumptions)
            {
                await _alertService.EvaluateHighConsumptionAsync(
                    meter,
                    totalConsumption,
                    billingMonthUtc,
                    periodEndUtc);
            }

            _logger.LogInformation(
                "Generated {GeneratedCount} bill(s) for {BillingMonth:yyyy-MM} at fixed tariff {Tariff} by user {UserId}. SkippedDuplicate={SkippedDuplicate}, SkippedNoReadings={SkippedNoReadings}.",
                billsToCreate.Count,
                billingMonthUtc,
                tariff,
                actorUserId,
                skippedDuplicateCount,
                skippedNoReadingsCount);
        }

        var message = billsToCreate.Count > 0
            ? $"Generated {billsToCreate.Count} bill(s) for {billingMonthUtc:MMMM yyyy} at {tariff:0.##}/kWh."
            : $"No bills generated for {billingMonthUtc:MMMM yyyy} (duplicates: {skippedDuplicateCount}, without readings: {skippedNoReadingsCount}).";

        return ServiceResult<GenerateBillsResponseDto>.Success(new GenerateBillsResponseDto
        {
            BillingMonth = billingMonthUtc,
            TariffPerKwh = tariff,
            GeneratedCount = billsToCreate.Count,
            SkippedDuplicateCount = skippedDuplicateCount,
            SkippedNoReadingsCount = skippedNoReadingsCount,
            GeneratedBills = generatedDtos,
            Message = message
        });
    }

    private async Task<(List<Meter> Meters, ServiceResult<GenerateBillsResponseDto>? Error)> ResolveTargetMetersAsync(
        GenerateBillRequest request,
        UserRole actorRole,
        Guid? actorZoneId)
    {
        if (request.MeterId.HasValue)
        {
            var meter = await _meterRepository.GetByIdAsync(request.MeterId.Value);
            if (meter is null)
            {
                return (new List<Meter>(), ServiceResult<GenerateBillsResponseDto>.Failure(
                    "Meter not found.",
                    ServiceErrorType.NotFound));
            }

            if (actorRole == UserRole.ZoneAdmin && meter.ZoneId != actorZoneId!.Value)
            {
                return (new List<Meter>(), ServiceResult<GenerateBillsResponseDto>.Failure(
                    "ZoneAdmins can only generate bills for meters in their assigned zone.",
                    ServiceErrorType.Forbidden));
            }

            if (request.ZoneId.HasValue && meter.ZoneId != request.ZoneId.Value)
            {
                return (new List<Meter>(), ServiceResult<GenerateBillsResponseDto>.Failure(
                    "Specified meter does not belong to the specified zone.",
                    ServiceErrorType.Validation));
            }

            return ([meter], null);
        }

        if (actorRole == UserRole.ZoneAdmin || request.ZoneId.HasValue)
        {
            var zoneId = actorRole == UserRole.ZoneAdmin ? actorZoneId!.Value : request.ZoneId!.Value;
            var zoneMeters = (await _meterRepository.GetByZoneIdAsync(zoneId))
                .Where(m => m.Status == MeterStatus.Active)
                .ToList();
            return (zoneMeters, null);
        }

        var allMeters = (await _meterRepository.GetAllAsync())
            .Where(m => m.Status == MeterStatus.Active)
            .ToList();
        return (allMeters, null);
    }

    private static (decimal TotalConsumption, List<BillDay> BillDays) BuildBillDays(
        List<MeterReading> orderedMonthReadings,
        MeterReading? priorReading,
        decimal tariff)
    {
        var dailyReadings = orderedMonthReadings
            .GroupBy(r => r.ReadingTimeStamp.Date)
            .Select(g => g.OrderByDescending(r => r.ReadingTimeStamp).First())
            .OrderBy(r => r.ReadingTimeStamp)
            .ToList();

        decimal previousValue = priorReading?.ReadingValue ?? orderedMonthReadings[0].ReadingValue;
        decimal totalConsumption = 0m;
        var billDays = new List<BillDay>(dailyReadings.Count);

        foreach (var reading in dailyReadings)
        {
            var dailyConsumption = Math.Max(0m, reading.ReadingValue - previousValue);
            totalConsumption += dailyConsumption;

            billDays.Add(new BillDay
            {
                ReadingDate = DateTime.SpecifyKind(reading.ReadingTimeStamp.Date, DateTimeKind.Utc),
                ReadingValue = reading.ReadingValue,
                Consumption = Math.Round(dailyConsumption, 2),
                Cost = Math.Round(dailyConsumption * tariff, 2, MidpointRounding.AwayFromZero)
            });

            previousValue = reading.ReadingValue;
        }

        return (totalConsumption, billDays);
    }

    private static BillDto MapToDto(Bill bill)
    {
        return new BillDto
        {
            Id = bill.Id,
            CustomerId = bill.CustomerId,
            CustomerName = bill.Customer?.FullName,
            MeterId = bill.MeterId,
            MeterNumber = bill.Meter?.MeterNumber,
            BillingMonth = bill.BillingMonth,
            TotalConsumption = bill.BillDays.Count > 0 ? Math.Round(bill.BillDays.Sum(d => d.Consumption), 2) : null,
            Amount = bill.Amount,
            DueDate = bill.DueDate,
            Status = bill.Status
        };
    }
}
