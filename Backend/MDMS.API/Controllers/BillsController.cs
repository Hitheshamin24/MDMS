using MDMS.Application.Interfaces;
using MDMS.Domain.Enums;
using Microsoft.AspNetCore.Mvc;

namespace MDMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BillsController : ControllerBase
{
    private readonly IBillService billService;
    public BillsController(IBillService billService)
    {
        this.billService = billService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var bills = await billService.GetAllAsync();
        return Ok(bills);
    }
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var bill = await billService.GetByIdAsync(id);

        if (bill is null)
            return NotFound();

        return Ok(bill);
    }
    [HttpGet("customer/{customerId:guid}")]
    public async Task<IActionResult> GetByCustomer(Guid customerId)
    {
        var bills = await billService.GetByCustomerIdAsync(customerId);
        return Ok(bills);
    }
        [HttpGet("meter/{meterId:guid}")]
    public async Task<IActionResult> GetByMeter(Guid meterId)
    {
        var bills = await billService.GetByMeterIdAsync(meterId);
        return Ok(bills);
    }
     [HttpGet("status/{status}")]
    public async Task<IActionResult> GetByStatus(BillStatus status)
    {
        var bills = await billService.GetByStatusAsync(status);
        return Ok(bills);
    }
}
