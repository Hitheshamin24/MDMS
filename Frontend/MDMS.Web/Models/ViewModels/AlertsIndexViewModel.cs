using MDMS.Web.Models.DTOs;

namespace MDMS.Web.Models.ViewModels;

public class AlertsIndexViewModel
{
    public List<AlertDto> Alerts { get; set; } = new();
    public List<MeterDto> Meters { get; set; } = new();
}
