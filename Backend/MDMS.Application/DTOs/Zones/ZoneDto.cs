namespace MDMS.Application.DTOs.Zones;

public class ZoneDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string Pincode { get; set; } = string.Empty;

    public string? Description { get; set; }

    public Guid? AssignedAdminId { get; set; }

    public string? AssignedAdminName { get; set; }

    public bool IsActive { get; set; }
}