using MDMS.Web.Models.DTOs;

namespace MDMS.Web.Models.ViewModels;

public class BulkMeterCommandsViewModel
{
    public List<MeterDto> AvailableMeters { get; set; } = new();
    public List<BulkCommandRequestStatusDto> RecentRequests { get; set; } = new();
    public BulkCommandRequestStatusDto? SelectedRequest { get; set; }
    public List<MeterCommandStatusDto> SelectedCommands { get; set; } = new();
}
