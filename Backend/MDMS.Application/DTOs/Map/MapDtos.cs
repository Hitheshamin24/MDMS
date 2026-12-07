using MDMS.Domain.Enums;

namespace MDMS.Application.DTOs.Map;

public class MapMeterMarkerDto
{
    public Guid MeterId { get; set; }

    public string MeterNumber { get; set; } = string.Empty;

    public Guid ZoneId { get; set; }

    public string ZoneName { get; set; } = string.Empty;

    public string? CustomerName { get; set; }

    public string TariffCategory { get; set; } = string.Empty;

    public MeterStatus Status { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }
}

public class MapZoneMarkerDto
{
    public Guid ZoneId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Location { get; set; } = string.Empty;

    public string Pincode { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public string? AssignedAdminName { get; set; }

    public int ActiveMeters { get; set; }

    public int InactiveMeters { get; set; }

    public int OpenAlerts { get; set; }

    public double Latitude { get; set; }

    public double Longitude { get; set; }
}

public class EnterpriseMapDto
{
    public List<MapZoneMarkerDto> Zones { get; set; } = new();

    public List<MapMeterMarkerDto> Meters { get; set; } = new();
}
