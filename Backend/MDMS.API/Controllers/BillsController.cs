using MDMS.API.Extensions;
using MDMS.Application.DTOs.Bills;
using MDMS.Application.DTOs.Payments;
using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class BillsController : ControllerBase
{
    private readonly IBillService _billService;
    private readonly IPaymentService _paymentService;
    private readonly IMeterService _meterService;
    private readonly IUserService _userService;
    private readonly ICurrentUserService _currentUser;

    public BillsController(
        IBillService billService,
        IPaymentService paymentService,
        IMeterService meterService,
        IUserService userService,
        ICurrentUserService currentUser)
    {
        _billService = billService;
        _paymentService = paymentService;
        _meterService = meterService;
        _userService = userService;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        if (_currentUser.IsEnterpriseAdmin)
            return Ok(await _billService.GetAllAsync());

        if (_currentUser.IsZoneAdmin)
        {
            if (_currentUser.ZoneId is not Guid zoneId)
                return Forbid();

            return Ok(await _billService.GetByZoneIdAsync(zoneId));
        }

        if (_currentUser.IsCustomer && _currentUser.UserId is Guid customerId)
            return Ok(await _billService.GetByCustomerIdAsync(customerId));

        return Forbid();
    }

    [HttpGet("paged")]
    public async Task<IActionResult> GetPaged([FromQuery] BillQueryRequest query)
    {
        if (_currentUser.IsZoneAdmin)
        {
            if (_currentUser.ZoneId is not Guid zoneId)
                return Forbid();

            if (query.ZoneId.HasValue && query.ZoneId.Value != zoneId)
                return Forbid();

            query.ZoneId = zoneId;
        }
        else if (_currentUser.IsCustomer)
        {
            if (_currentUser.UserId is not Guid customerId)
                return Forbid();

            if (query.CustomerId.HasValue && query.CustomerId.Value != customerId)
                return Forbid();

            if (query.ZoneId.HasValue && query.ZoneId.Value != _currentUser.ZoneId)
                return Forbid();

            query.CustomerId = customerId;
        }
        else if (!_currentUser.IsEnterpriseAdmin)
        {
            return Forbid();
        }

        return Ok(await _billService.GetPagedAsync(query));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var bill = await _billService.GetByIdAsync(id);
        if (bill is null)
            return NotFound();

        if (_currentUser.IsEnterpriseAdmin)
            return Ok(bill);

        if (_currentUser.IsZoneAdmin)
        {
            var meter = await _meterService.GetByIdAsync(bill.MeterId);
            if (meter is null || _currentUser.ZoneId is not Guid zoneId || meter.ZoneId != zoneId)
                return Forbid();

            return Ok(bill);
        }

        if (_currentUser.IsCustomer && _currentUser.UserId == bill.CustomerId)
            return Ok(bill);

        return Forbid();
    }

    [HttpGet("customer/{customerId:guid}")]
    public async Task<IActionResult> GetByCustomer(Guid customerId)
    {
        if (_currentUser.IsCustomer)
        {
            if (_currentUser.UserId != customerId)
                return Forbid();
        }
        else if (_currentUser.IsZoneAdmin)
        {
            var customer = await _userService.GetByIdAsync(customerId);
            if (customer is null)
                return NotFound();

            if (_currentUser.ZoneId is not Guid zoneId || customer.ZoneId != zoneId)
                return Forbid();
        }
        else if (!_currentUser.IsEnterpriseAdmin)
        {
            return Forbid();
        }

        var bills = await _billService.GetByCustomerIdAsync(customerId);
        return Ok(bills);
    }

    [HttpGet("meter/{meterId:guid}")]
    public async Task<IActionResult> GetByMeter(Guid meterId)
    {
        if (!_currentUser.IsEnterpriseAdmin)
        {
            var meter = await _meterService.GetByIdAsync(meterId);
            if (meter is null)
                return NotFound();

            if (_currentUser.IsZoneAdmin)
            {
                if (_currentUser.ZoneId is not Guid zoneId || meter.ZoneId != zoneId)
                    return Forbid();
            }
            else if (_currentUser.IsCustomer)
            {
                if (_currentUser.UserId != meter.CustomerId)
                    return Forbid();
            }
            else
            {
                return Forbid();
            }
        }

        var bills = await _billService.GetByMeterIdAsync(meterId);
        return Ok(bills);
    }

    [HttpGet("status/{status}")]
    public async Task<IActionResult> GetByStatus(BillStatus status)
    {
        if (_currentUser.IsEnterpriseAdmin)
            return Ok(await _billService.GetByStatusAsync(status));

        if (_currentUser.IsZoneAdmin)
        {
            if (_currentUser.ZoneId is not Guid zoneId)
                return Forbid();

            return Ok(await _billService.GetByZoneIdAndStatusAsync(zoneId, status));
        }

        if (_currentUser.IsCustomer && _currentUser.UserId is Guid customerId)
            return Ok(await _billService.GetByCustomerIdAndStatusAsync(customerId, status));

        return Forbid();
    }

    [HttpPost("{id:guid}/payments/mock")]
    public async Task<IActionResult> ProcessMockPayment(Guid id, [FromBody] MockPaymentRequest request)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _paymentService.ProcessMockPaymentAsync(
            id,
            request,
            _currentUser.UserId,
            actorRole);

        return this.ToActionResult(result);
    }

    [HttpGet("{id:guid}/payments")]
    public async Task<IActionResult> GetPaymentsForBill(Guid id)
    {
        if (_currentUser.Role is not UserRole actorRole)
            return Unauthorized();

        var result = await _paymentService.GetByBillIdAsync(
            id,
            _currentUser.UserId,
            actorRole,
            _currentUser.ZoneId);

        return this.ToActionResult(result);
    }
}
