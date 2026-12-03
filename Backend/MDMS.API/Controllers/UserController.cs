using MDMS.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
namespace MDMS.API.Controllers;
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService userService;

    public UsersController(IUserService userService)
    {
        this.userService=userService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var users=await userService.GetAllAsync();
        return Ok(users);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var user=await userService.GetByIdAsync(id);
        if(user is null)
        {
            return NotFound();
        }
        return Ok(user);
    }

    [HttpGet("zone/{zoneId:guid}")]
    public async Task<IActionResult> GetByZone(Guid zoneId)
    {
        var users=await userService.GetByZoneIdAsync(zoneId);
        return Ok(users);
    }
}
