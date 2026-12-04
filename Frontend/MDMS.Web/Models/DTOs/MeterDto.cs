namespace MDMS.Web.Models.DTOs;

public class MeterDto
{
    public Guid Id { get; set; }
    public string MeterNumber { get; set; } = string.Empty;
    public Guid CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public Guid ZoneId { get; set; }
    public string ZoneName { get; set; } = string.Empty;
    public int Status { get; set; }
    public DateTime InstalledDate { get; set; }
    public string TariffCategory { get; set; } = string.Empty;
}