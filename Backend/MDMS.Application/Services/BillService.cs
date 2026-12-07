using MDMS.Application.Common;
using MDMS.Application.DTOs.Bills;
using MDMS.Application.Interfaces;
using MDMS.Domain.Entities;
using MDMS.Domain.Enums;

namespace MDMS.Application.Services;

public class BillService : IBillService
{
    private readonly IBillRepository _billRepository;

    public BillService(IBillRepository billRepository)
    {
        _billRepository = billRepository;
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
            Amount = bill.Amount,
            DueDate = bill.DueDate,
            Status = bill.Status
        };
    }
}