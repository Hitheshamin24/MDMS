using MDMS.Web.Models.DTOs;

namespace MDMS.Web.Models.ViewModels;

public class BillsIndexViewModel
{
    public List<BillDto> Bills { get; set; } = new();
    public List<ZoneDto> Zones { get; set; } = new();
}
