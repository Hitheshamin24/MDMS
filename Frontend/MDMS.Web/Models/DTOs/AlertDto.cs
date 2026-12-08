namespace MDMS.Web.Models.DTOs;

public class AlertDto
{
    public Guid Id { get; set; }

    public Guid ZoneId { get; set; }
    public string? ZoneName { get; set; }

    public Guid? MeterId { get; set; }
    public string? MeterNumber { get; set; }

    public Guid? CustomerId { get; set; }
    public string? CustomerName { get; set; }

    public int Type { get; set; }
    public int Severity { get; set; }
    public int Status { get; set; }
    public DateTime CreatedAt { get; set; }
}