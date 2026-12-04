using MDMS.Web.Models.DTOs;

namespace MDMS.Web.Models.ViewModels;

public class DashboardViewModel
{
    public int TotalUsers { get; set; }
    public int TotalMeters { get; set; }
    public List<UserDto> Users { get; set; } = new();
    public List<MeterDto> Meters { get; set; } = new();
}