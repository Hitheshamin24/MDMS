namespace MDMS.Web.Models.ViewModels;

public class DashboardViewModel
{
    public int TotalUsers { get; set; }
    public int TotalMeters { get; set; }
    public int TotalZones { get; set; }
    public  int TotalBills {get;set;}
    public decimal TotalBillAmount{get;set;}
    public List<DTOs.UserDto> Users { get; set; } = new();
    public List<DTOs.MeterDto> Meters { get; set; } = new();
    public List<DTOs.ZoneDto> Zones { get; set; } = new();
    public List<DTOs.BillDto> Bills { get; set; } = new();
}